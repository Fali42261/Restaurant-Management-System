using System.Net.Http.Json;
using System.Net.Http.Headers;
using RestaurantManagement.UI2.Core;

namespace RestaurantManagement.UI2.Services;

public sealed class AuthenticationService(HttpClient httpClient) : IAuthenticationService
{
    public async Task<bool> LoginAsync(string identifier, string password, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(ApiClientConfiguration.Routes.Login,
            new { identifier, password }, cancellationToken);
        if (!response.IsSuccessStatusCode) return false;
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.AccessToken)) return false;
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.AccessTokenStorageKey, result.AccessToken);
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.OwnerIdStorageKey, result.User.OwnerId.ToString());
        return true;
    }

    public async Task<bool> RegisterOwnerAsync(RegisterOwnerInput input, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(ApiClientConfiguration.Routes.RegisterOwner, input, cancellationToken);
        if (!response.IsSuccessStatusCode) return false;
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.AccessToken)) return false;
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.AccessTokenStorageKey, result.AccessToken);
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.OwnerIdStorageKey, result.User.OwnerId.ToString());
        return true;
    }

    public async Task<OwnerProfile?> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var token = await GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return null;
        using var request = new HttpRequestMessage(HttpMethod.Get, ApiClientConfiguration.Routes.Profile);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<OwnerProfile>(cancellationToken: cancellationToken);
    }

    public async Task ChangePasswordAsync(string identifier, string currentPassword, string newPassword, string confirmPassword, CancellationToken cancellationToken = default)
    {
        var token = await GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) throw new UnauthorizedAccessException("Sign in before changing the password.");
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiClientConfiguration.Routes.ChangePassword)
        {
            Content = JsonContent.Create(new { identifier, currentPassword, newPassword, confirmPassword })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var message = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(message) ? "Password change failed." : message);
        }
    }

    public Task<string?> GetTokenAsync() => SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);
    public Task LogoutAsync()
    {
        SecureStorage.Default.Remove(ApiClientConfiguration.AccessTokenStorageKey);
        SecureStorage.Default.Remove(ApiClientConfiguration.OwnerIdStorageKey);
        return Task.CompletedTask;
    }

    private sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc, OwnerProfile User);
}
