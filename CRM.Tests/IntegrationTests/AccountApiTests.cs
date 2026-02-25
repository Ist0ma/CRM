using System.Net;
using System.Net.Http.Json;
using CRM.Shared.Account;
using Xunit;

namespace CRM.Tests.IntegrationTests;

public class AccountApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AccountApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task RegisterAndLogin_ShouldBeSuccessful()
    {
        //Register
        var registerRequest = new RegisterRequest
        {
            Username = "newuser_" + Guid.NewGuid().ToString("N"),
            Password = "SecurePassword123!"
        };

        var registerResponse = await _client.PostAsJsonAsync("/api/register", registerRequest);
        
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        //Login
        var loginRequest = new LoginRequest
        {
            Username = registerRequest.Username,
            Password = registerRequest.Password
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/login", loginRequest);
        
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginResult?.Token);
        Assert.Equal(registerRequest.Username, loginResult?.Username);
    }

    [Fact]
    public async Task Login_WithIncorrectPassword_ShouldReturnUnsuccessUnauthorized()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "WrongPassword"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/login", request);

        // Assert
        Assert.False(response.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
