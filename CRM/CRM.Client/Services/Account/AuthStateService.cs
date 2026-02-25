using System.Text.Json;
namespace CRM.Client.Services.Account;

public class AuthStateService
{
    private readonly TokenStorage _tokenStorage;

    public event Action? OnChange;
    public string? CurrentUser { get; private set; }

    public AuthStateService(TokenStorage tokenStorage)
    {
        _tokenStorage = tokenStorage;
    }

    public async Task UpdateAuthStateAsync()
    {
        var token = await _tokenStorage.GetTokenAsync();
        CurrentUser = string.IsNullOrEmpty(token) ? null : GetUsernameFromToken(token);
        NotifyStateChanged();
    }

    private string? GetUsernameFromToken(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            var payload = parts[1];
            var jsonBytes = ParseBase64WithoutPadding(payload);
            var json = System.Text.Encoding.UTF8.GetString(jsonBytes);
            var doc = JsonDocument.Parse(json);

            return doc.RootElement.TryGetProperty("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name", out var name)
                ? name.GetString()
                : null;
        }
        catch
        {
            return null;
        }
    }

    private byte[] ParseBase64WithoutPadding(string base64)
    {
        switch (base64.Length % 4)
        {
            case 2: base64 += "=="; break;
            case 3: base64 += "="; break;
        }
        return Convert.FromBase64String(base64);
    }

    private void NotifyStateChanged() => OnChange?.Invoke();
}
