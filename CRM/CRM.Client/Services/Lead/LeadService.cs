using CRM.Shared.Lead;
using System.Net.Http.Json;

namespace CRM.Client.Services.Lead;
public class LeadService
{
    private readonly HttpClient _httpClient;

    public LeadService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<bool> CreateLeadAsync(CreateLeadRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/leads", request);
        return response.IsSuccessStatusCode;
    }
    public async Task<PagedResult?> GetLeadsAsync(LeadFilterRequest filter)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/leads/filter", filter);

        if (!response.IsSuccessStatusCode)
        {
            response.EnsureSuccessStatusCode();
        }

        return await response.Content.ReadFromJsonAsync<PagedResult>();
    }
    public async Task<bool> DeleteLeadAsync(int id)
    {
        var response = await _httpClient.DeleteAsync($"/api/leads/{id}");
        return response.IsSuccessStatusCode;
    }
    public async Task<bool> UpdateLeadAsync(UpdateLeadRequest request)
    {
        var response = await _httpClient.PutAsJsonAsync($"/api/leads/{request.Id}", request);
        return response.IsSuccessStatusCode;
    }
    public async Task<bool> UpdateLeadStatusAsync(UpdateLeadStatusRequest request)
    {
        var response = await _httpClient.PutAsJsonAsync($"/api/leads/{request.Id}/status", request);
        return response.IsSuccessStatusCode;
    }
}