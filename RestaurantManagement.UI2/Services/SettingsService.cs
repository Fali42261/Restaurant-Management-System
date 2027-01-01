using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using RestaurantManagement.UI2.Core;
using RestaurantManagement.UI2.Models;
namespace RestaurantManagement.UI2.Services;
public interface ISettingsService
{
    Task<SettingsDocument> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(SettingsDocument settings, CancellationToken cancellationToken = default);
}
public sealed class SettingsService(HttpClient httpClient, IAuthenticationService authenticationService) : ISettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public async Task<SettingsDocument> GetAsync(CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(HttpMethod.Get, cancellationToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<SettingsDocument>(JsonOptions, cancellationToken) ?? new SettingsDocument();
    }
    public async Task SaveAsync(SettingsDocument settings, CancellationToken cancellationToken = default)
    {
        using var request = await CreateRequestAsync(HttpMethod.Put, cancellationToken);
        request.Content = JsonContent.Create(settings, options: JsonOptions);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }
    private async Task<HttpRequestMessage> CreateRequestAsync(HttpMethod method, CancellationToken cancellationToken)
    {
        var token = await authenticationService.GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) throw new UnauthorizedAccessException("Please sign in again to manage settings.");
        var request = new HttpRequestMessage(method, ApiClientConfiguration.Routes.Settings);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(string.IsNullOrWhiteSpace(body) ? $"Settings request failed ({(int)response.StatusCode})." : body, null, response.StatusCode);
    }
}
