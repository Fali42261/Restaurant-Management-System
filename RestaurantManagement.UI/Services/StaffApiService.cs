using System.Text.Json;
using RestaurantManagement.UI.Configuration;
using RestaurantManagement.UI.Models;
using RestaurantManagement.UI.Services.Api;

namespace RestaurantManagement.UI.Services;

public sealed class StaffApiService
{
    private readonly ApiClient _client = new();

    public Task<StaffListResponse?> GetStaffAsync() =>
        _client.GetAsync<StaffListResponse>(AppConfig.Routes.StaffList, authorized: true);

    public async Task CreateStaffAsync(StaffCreateRequest request)
    {
        await _client.PostAsync<JsonElement>(AppConfig.Routes.StaffCreate, request, authorized: true);
    }

    public async Task UpdateStaffAsync(int userId, StaffUpdateRequest request)
    {
        await _client.PutAsync<JsonElement>(string.Format(AppConfig.Routes.StaffUpdate, userId), request, authorized: true);
    }

    public async Task DeleteStaffAsync(int userId)
    {
        await _client.DeleteAsync<JsonElement>(string.Format(AppConfig.Routes.StaffDelete, userId), authorized: true);
    }
}
