using System.Net.Http.Json;

namespace RestaurantManagement.UI2.Services;

public sealed class AuthenticationService(HttpClient httpClient) : IAuthenticationService
{
    private static string BaseAddress =>
#if ANDROID
        "http://10.0.2.2:5078/";
#else
        "http://localhost:5078/";
#endif

    public async Task<bool> LoginAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        httpClient.BaseAddress = new Uri(BaseAddress);
        using var response = await httpClient.PostAsJsonAsync("api/auth/login",
            new { email, password }, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return false;

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.AccessToken))
            return false;

        await SecureStorage.Default.SetAsync("swapdigit_access_token", result.AccessToken);
        return true;
    }

    public Task<string?> GetTokenAsync() => SecureStorage.Default.GetAsync("swapdigit_access_token");

    public Task LogoutAsync()
    {
        SecureStorage.Default.Remove("swapdigit_access_token");
        return Task.CompletedTask;
    }

    private sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc,
        string Email, string Role);
}
