using Microsoft.AspNetCore.SignalR.Client;

namespace CRM.Client.Services.Lead;
public class LeadHubService : IAsyncDisposable
{
    private HubConnection? _hubConnection;
    public event Action? OnLeadChanged;

    public async Task StartAsync(string hubUrl)
    {
        _hubConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl)
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.On("LeadChanged", () =>
        {
            OnLeadChanged?.Invoke();
        });

        await _hubConnection.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }
    }
}
