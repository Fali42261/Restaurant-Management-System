using System.Net.Http.Json;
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
        return true;
    }

    public Task<string?> GetTokenAsync() =>
        SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);

    public Task LogoutAsync()
    {
        SecureStorage.Default.Remove(ApiClientConfiguration.AccessTokenStorageKey);
        return Task.CompletedTask;
    }

    private sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc, OwnerProfile User);
    private sealed record OwnerProfile(Guid OwnerId, string FullName, string Email, string MobileNumber, string Initials, string? ProfileImageBase64);
}