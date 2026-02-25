using CRM.Shared.Account;
using System.Net.Http.Json;
using System.Text.Json;
namespace CRM.Client.Services.Account;

public class AuthService
{
    private readonly HttpClient _httpClient;

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<(bool Success, LoginResponse? Data, List<string> Errors)> LoginAsync(LoginRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/login", request);

        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<LoginResponse>();
            return (true, data, new List<string>());
        }

        var errors = await GetErrorsFromResponse(response);
        return (false, null, errors);
    }

    public async Task<(bool Success, List<string> Errors)> RegisterAsync(RegisterRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/register", request);

        if (response.IsSuccessStatusCode)
        {
            return (true, new List<string>());
        }

        var errors = await GetErrorsFromResponse(response);
        return (false, errors);
    }

    public async Task<(bool Success, List<string> Errors)> ChangePasswordAsync(ChangePasswordRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/change-password", request);

        if (response.IsSuccessStatusCode)
        {
            return (true, new List<string>());
        }

        var errors = await GetErrorsFromResponse(response);
        return (false, errors);
    }

    private async Task<List<string>> GetErrorsFromResponse(HttpResponseMessage response)
    {
        var errors = new List<string>();

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            errors.Add("Invalid username or password.");
        }
        else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            try
            {
                var content = await response.Content.ReadAsStringAsync();

                if (string.IsNullOrWhiteSpace(content))
                {
                    errors.Add("An unexpected error occurred.");
                }
                else
                {
                    try
                    {
                        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        if (problem?.Errors?.Any() == true)
                        {
                            errors.AddRange(problem.Errors.SelectMany(x => x.Value));
                        }
                        else
                        {
                            errors.Add(content);
                        }
                    }
                    catch
                    {
                        errors.Add(content);
                    }
                }
            }
            catch
            {
                errors.Add("An unexpected error occurred.");
            }
        }
        else if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            var message = await response.Content.ReadAsStringAsync();
            errors.Add(string.IsNullOrEmpty(message) ? "Too many requests. Please try again later." : message);
        }
        else
        {
            errors.Add("An unexpected error occurred.");
        }

        return errors;
    }

    private class ValidationProblemDetails
    {
        public Dictionary<string, string[]>? Errors { get; set; }
    }
}
