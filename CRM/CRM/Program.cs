using CRM.Components;
using CRM.DAL;
using CRM.DAL.Interfaces;
using CRM.Data;
using CRM.Hubs;
using CRM.Models;
using CRM.Services;
using CRM.Shared.Account;
using CRM.Shared.Lead;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FluentValidation;
using CRM.Validators;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

public class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        builder.Services.AddRazorComponents()
            .AddInteractiveWebAssemblyComponents();

        var jwtKey = builder.Configuration["Jwt:SecretKey"]!;
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ValidateIssuer = false,
                    ValidateAudience = false
                };
            });

        builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

        builder.Services.AddSignalR();
        builder.Services.AddScoped<PasswordHasher>();
        builder.Services.AddAuthorization();
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
        builder.Services.AddScoped<PasswordHasher>();
        builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy("fixed", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? httpContext.Request.Headers.Host.ToString(),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1)
                    }));
        });

        var app = builder.Build();

        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseWebAssemblyDebugging();
        }
        else
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }
        app.UseHttpsRedirection();

        app.UseStaticFiles();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.UseAntiforgery();

        app.MapRazorComponents<App>()
            .AddInteractiveWebAssemblyRenderMode()
            .AddAdditionalAssemblies(typeof(CRM.Client._Imports).Assembly);

        app.MapPost("/api/login", async (LoginRequest request, IUnitOfWork unitOfWork, PasswordHasher hasher, IValidator<LoginRequest> validator) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var user = await unitOfWork.Users.GetByUsernameAsync(request.Username);

            if (user != null && hasher.VerifyPassword(request.Password, user.PasswordHash))
            {
                var token = GenerateJwtToken(user.Username, jwtKey);
                return Results.Ok(new LoginResponse { Token = token, Username = user.Username });
            }

            return Results.Unauthorized();
        }).RequireRateLimiting("fixed");

        app.MapPost("/api/register", async (RegisterRequest request, IUnitOfWork unitOfWork, PasswordHasher hasher, IValidator<RegisterRequest> validator) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            if (await unitOfWork.Users.AnyAsync(u => u.Username == request.Username))
            {
                return Results.BadRequest("Username already exists");
            }

            var user = new User
            {
                Username = request.Username,
                PasswordHash = hasher.HashPassword(request.Password)
            };

            await unitOfWork.Users.AddAsync(user);
            await unitOfWork.SaveChangesAsync();

            return Results.Ok("User registered successfully");
        }).RequireRateLimiting("fixed");

        string GenerateJwtToken(string username, string jwtKey)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, username)
            };

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        app.MapPost("/api/change-password", async (ChangePasswordRequest request, IUnitOfWork unitOfWork, PasswordHasher hasher, HttpContext httpContext, IValidator<ChangePasswordRequest> validator) =>
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var username = httpContext.User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await unitOfWork.Users.GetByUsernameAsync(username);
            if (user == null)
                return Results.Unauthorized();

            if (!hasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
                return Results.BadRequest("Current password is incorrect");

            user.PasswordHash = hasher.HashPassword(request.NewPassword);
            unitOfWork.Users.Update(user);
            await unitOfWork.SaveChangesAsync();

            return Results.Ok("Password changed successfully");
        }).RequireAuthorization().RequireRateLimiting("fixed");

        app.MapPost("/api/leads/filter", async (LeadFilterRequest filter, IUnitOfWork unitOfWork, HttpContext httpContext) =>
        {
            var username = httpContext.User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await unitOfWork.Users.GetByUsernameAsync(username);
            var (leads, totalCount) = await unitOfWork.Leads.GetFilteredPagedAsync(filter, user?.Id);

            var leadsDto = leads.Select(l => new LeadDto
            {
                Id = l.Id,
                Name = l.Name,
                Phone = l.Phone,
                Email = l.Email,
                Status = l.Status.ToString(),
                Comment = l.Comment,
                CreatedBy = l.User.Username
            }).ToList();

            var result = new PagedResult
            {
                Items = leadsDto,
                TotalCount = totalCount,
                PageNumber = filter.PageNumber,
                PageSize = filter.PageSize
            };

            return Results.Ok(result);
        }).RequireAuthorization();

        app.MapPost("/api/leads", async (CreateLeadRequest request, IUnitOfWork unitOfWork, HttpContext httpContext, IHubContext<LeadHub> hubContext) =>
        {
            var username = httpContext.User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await unitOfWork.Users.GetByUsernameAsync(username);
            if (user == null)
                return Results.Unauthorized();

            var lead = new Lead
            {
                Name = request.Name,
                Phone = request.Phone,
                Email = request.Email,
                Comment = request.Comment,
                Status = LeadStatus.New,
                UserId = user.Id
            };

            await unitOfWork.Leads.AddAsync(lead);
            await unitOfWork.SaveChangesAsync();
            await hubContext.Clients.All.SendAsync("LeadChanged");

            return Results.Ok("Lead created successfully");
        }).RequireAuthorization();

        app.MapPut("/api/leads/{id}", async (int id, UpdateLeadRequest request, IUnitOfWork unitOfWork, HttpContext httpContext, IHubContext<LeadHub> hubContext) =>
        {
            var username = httpContext.User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await unitOfWork.Users.GetByUsernameAsync(username);
            if (user == null)
                return Results.Unauthorized();

            var lead = await unitOfWork.Leads.GetByIdAsync(id);
            if (lead == null)
                return Results.NotFound("Lead not found");

            if (lead.UserId != user.Id)
                return Results.Forbid();

            lead.Name = request.Name;
            lead.Phone = request.Phone;
            lead.Email = request.Email;
            lead.Comment = request.Comment;
            lead.Status = Enum.Parse<LeadStatus>(request.Status);

            unitOfWork.Leads.Update(lead);
            await unitOfWork.SaveChangesAsync();
            await hubContext.Clients.All.SendAsync("LeadChanged");

            return Results.Ok("Lead updated successfully");
        }).RequireAuthorization();

        app.MapPut("/api/leads/{id}/status", async (int id, UpdateLeadStatusRequest request, IUnitOfWork unitOfWork, IHubContext<LeadHub> hubContext) =>
        {
            var lead = await unitOfWork.Leads.GetByIdAsync(id);
            if (lead == null)
                return Results.NotFound("Lead not found");

            lead.Status = Enum.Parse<LeadStatus>(request.Status);
            lead.Comment = request.Comment;

            unitOfWork.Leads.Update(lead);
            await unitOfWork.SaveChangesAsync();
            await hubContext.Clients.All.SendAsync("LeadChanged");

            return Results.Ok("Lead status updated successfully");
        }).RequireAuthorization();

        app.MapDelete("/api/leads/{id}", async (int id, IUnitOfWork unitOfWork, HttpContext httpContext, IHubContext<LeadHub> hubContext) =>
        {
            var username = httpContext.User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return Results.Unauthorized();

            var user = await unitOfWork.Users.GetByUsernameAsync(username);
            if (user == null)
                return Results.Unauthorized();

            var lead = await unitOfWork.Leads.GetByIdAsync(id);
            if (lead == null)
                return Results.NotFound("Lead not found");

            if (lead.UserId != user.Id)
                return Results.Forbid();

            unitOfWork.Leads.Delete(lead);
            await unitOfWork.SaveChangesAsync();
            await hubContext.Clients.All.SendAsync("LeadChanged");

            return Results.Ok("Lead deleted successfully");
        }).RequireAuthorization();

        // Seed data
        using (var scope = app.Services.CreateScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var hasher = scope.ServiceProvider.GetRequiredService<PasswordHasher>();

            if (!await unitOfWork.Users.AnyAsync(u => u.Username == "admin"))
            {
                await unitOfWork.Users.AddAsync(new User
                {
                    Username = "admin",
                    PasswordHash = hasher.HashPassword("password")
                });
                await unitOfWork.SaveChangesAsync();
            }
        }

        app.MapHub<LeadHub>("/leadhub");

        app.Run();
    }
}