using CRM.Client.Services.Account;
using CRM.Client.Services.Lead;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.FluentUI.AspNetCore.Components;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddScoped<TokenStorage>();
builder.Services.AddTransient<AuthHandler>();

builder.Services.AddHttpClient("", client =>
    client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress))
    .AddHttpMessageHandler<AuthHandler>();

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<LeadService>();
builder.Services.AddScoped<LeadHubService>();
builder.Services.AddScoped<AuthStateService>();
builder.Services.AddFluentUIComponents();

await builder.Build().RunAsync();
