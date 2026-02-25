using System.Net;
using System.Net.Http.Json;
using CRM.Shared.Account;
using Xunit;

namespace CRM.Tests.IntegrationTests;

public class RateLimitingTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public RateLimitingTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetLogin_WhenLimitExceeded_ShouldReturnOkThenTooManyRequests()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "password"
        };
        
        List<HttpResponseMessage> responses = new();

        // Act
        for (int i = 0; i < 25; i++)
        {
            var res = await _client.PostAsJsonAsync("/api/login", request);
            responses.Add(res);
        }

        // Assert
        var first = responses.First();
        var last = responses.Last();
        
        Assert.True(first.StatusCode == HttpStatusCode.OK);
        Assert.True(last.StatusCode == HttpStatusCode.TooManyRequests);
    }
}
