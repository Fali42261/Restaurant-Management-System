using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using RestaurantManagement.UI2.Core;

namespace RestaurantManagement.UI2.Services;

public sealed class AuthenticationService(HttpClient httpClient) : IAuthenticationService
{
    private const string CachedProfileKey = "swapdigit_cached_owner_profile";
    private const string OfflineSessionExpiresKey = "swapdigit_offline_session_expires_utc";
    private const string OfflineSessionKey = "swapdigit_offline_session_active";
    private const string AccessTokenExpiresKey = "swapdigit_access_token_expires_utc";
    private static readonly TimeSpan OfflineSessionLifetime = TimeSpan.FromDays(7);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly SemaphoreSlim RefreshLock = new(1, 1);

    public async Task<bool> LoginAsync(string identifier, string password, CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new InvalidOperationException("Internet is required for a new sign-in. If you have signed in on this device before, choose Use saved offline session.");
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
            return false;

        using var response = await httpClient.PostAsJsonAsync(ApiClientConfiguration.Routes.Login, new { identifier, password }, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized) return false;
            throw new InvalidOperationException(await ReadApiErrorMessageAsync(response, cancellationToken, "Sign-in failed. Please try again."));
        }
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.AccessToken) || string.IsNullOrWhiteSpace(result.RefreshToken) || result.User is null) return false;
        await StoreAuthenticatedSessionAsync(result);
        return true;
    }

    public async Task<bool> RegisterOwnerAsync(RegisterOwnerInput input, CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new InvalidOperationException("Internet connection is required to create an owner account. Registration is never queued as an offline operation.");
        using var response = await httpClient.PostAsJsonAsync(ApiClientConfiguration.Routes.RegisterOwner, input, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadApiErrorMessageAsync(response, cancellationToken));
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.AccessToken) || string.IsNullOrWhiteSpace(result.RefreshToken) || result.User is null) return false;
        await StoreAuthenticatedSessionAsync(result);
        return true;
    }

    public async Task<bool> ContinueOfflineAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var token = await SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);
        var refreshToken = await SecureStorage.Default.GetAsync(ApiClientConfiguration.RefreshTokenStorageKey);
        var ownerId = await SecureStorage.Default.GetAsync(ApiClientConfiguration.OwnerIdStorageKey);
        var cachedProfile = await SecureStorage.Default.GetAsync(CachedProfileKey);
        var expiresText = await SecureStorage.Default.GetAsync(OfflineSessionExpiresKey);
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(refreshToken) ||
            string.IsNullOrWhiteSpace(ownerId) || string.IsNullOrWhiteSpace(cachedProfile) ||
            !DateTimeOffset.TryParse(expiresText, out var expiresAt) || expiresAt <= DateTimeOffset.UtcNow)
            return false;
        var profile = JsonSerializer.Deserialize<OwnerProfile>(cachedProfile, JsonOptions);
        if (profile is null || profile.OwnerId.ToString() != ownerId) return false;
        await SecureStorage.Default.SetAsync(OfflineSessionKey, "true");
        return true;
    }

    public async Task<bool> RestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        // Read the stored token without triggering a network refresh first. When offline,
        // an expired access token must not prevent a still-valid cached session from opening.
        var token = await SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);
        var refreshToken = await SecureStorage.Default.GetAsync(ApiClientConfiguration.RefreshTokenStorageKey);
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(refreshToken)) return false;

        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            return await ContinueOfflineAsync(cancellationToken);

        try
        {
            SecureStorage.Default.Remove(OfflineSessionKey);
            var profile = await GetProfileAsync(cancellationToken);
            if (profile is null) return false;
            await SecureStorage.Default.SetAsync(CachedProfileKey, JsonSerializer.Serialize(profile, JsonOptions));
            await SecureStorage.Default.SetAsync(OfflineSessionExpiresKey, DateTimeOffset.UtcNow.Add(OfflineSessionLifetime).ToString("O"));
            SecureStorage.Default.Remove(OfflineSessionKey);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            // The server rejected both access and refresh credentials: do not revive a revoked session offline.
            await ClearSessionAsync();
            return false;
        }
        catch (HttpRequestException)
        {
            return await ContinueOfflineAsync(cancellationToken);
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return await ContinueOfflineAsync(cancellationToken);
        }
    }

    public Task<bool> RefreshSessionAsync(CancellationToken cancellationToken = default) =>
        RefreshSessionCoreAsync(forceRefresh: false, cancellationToken);

    private async Task<bool> RefreshSessionCoreAsync(bool forceRefresh, CancellationToken cancellationToken)
    {
        await RefreshLock.WaitAsync(cancellationToken);
        try
        {
            if (!forceRefresh && DateTimeOffset.TryParse(
                await SecureStorage.Default.GetAsync(AccessTokenExpiresKey), out var currentExpiry) &&
                currentExpiry > DateTimeOffset.UtcNow.AddMinutes(2))
                return true;

            var currentRefreshToken = await SecureStorage.Default.GetAsync(ApiClientConfiguration.RefreshTokenStorageKey);
        if (string.IsNullOrWhiteSpace(currentRefreshToken)) return false;

        using var response = await httpClient.PostAsJsonAsync(
            ApiClientConfiguration.Routes.Refresh,
            new { refreshToken = currentRefreshToken },
            cancellationToken);

        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
            return false;
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Session refresh failed with status {(int)response.StatusCode}.", null, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.AccessToken) || string.IsNullOrWhiteSpace(result.RefreshToken) || result.User is null)
            throw new InvalidOperationException("The server returned an incomplete refreshed session.");

            await StoreAuthenticatedSessionAsync(result);
            return true;
        }
        finally
        {
            RefreshLock.Release();
        }
    }

    public async Task<OwnerProfile?> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        if (await SecureStorage.Default.GetAsync(OfflineSessionKey) == "true")
        {
            var cached = await SecureStorage.Default.GetAsync(CachedProfileKey);
            return string.IsNullOrWhiteSpace(cached) ? null : JsonSerializer.Deserialize<OwnerProfile>(cached, JsonOptions);
        }

        var token = await GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return null;
        var response = await SendProfileRequestAsync(token, cancellationToken);
        if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
        {
            response.Dispose();
            if (!await RefreshSessionCoreAsync(forceRefresh: true, cancellationToken))
                throw new UnauthorizedAccessException("Your session has expired or was signed out. Please sign in again.");
            token = await GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token)) throw new UnauthorizedAccessException("Your session has expired. Please sign in again.");
            response = await SendProfileRequestAsync(token, cancellationToken);
        }

        using (response)
        {
            if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Your session has expired or was revoked. Please sign in again.");
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Profile validation failed with status {(int)response.StatusCode}.", null, response.StatusCode);
            var profile = await response.Content.ReadFromJsonAsync<OwnerProfile>(JsonOptions, cancellationToken);
            if (profile is not null)
                await SecureStorage.Default.SetAsync(CachedProfileKey, JsonSerializer.Serialize(profile, JsonOptions));
            return profile;
        }
    }

    private async Task<HttpResponseMessage> SendProfileRequestAsync(string token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ApiClientConfiguration.Routes.Profile);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await httpClient.SendAsync(request, cancellationToken);
    }

    public async Task ChangePasswordAsync(string identifier, string currentPassword, string newPassword, string confirmPassword, CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new InvalidOperationException("Password cannot be changed offline. Connect to the internet and try again. No password change has been queued.");
        var token = await GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) throw new UnauthorizedAccessException("Sign in before changing the password.");
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiClientConfiguration.Routes.ChangePassword)
        {
            Content = JsonContent.Create(new { identifier, currentPassword, newPassword, confirmPassword })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadApiErrorMessageAsync(response, cancellationToken, "Password change failed."));
        // Password change revokes all sessions server-side, including this device.
        await ClearSessionAsync();
    }

    public async Task RequestPasswordResetOtpAsync(string email, CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new InvalidOperationException("An internet connection is required to request a password reset code.");
        using var response = await httpClient.PostAsJsonAsync(
            ApiClientConfiguration.Routes.RequestPasswordResetOtp, new { email }, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadApiErrorMessageAsync(response, cancellationToken, "Could not send the verification code."));
    }

    public async Task<string> VerifyPasswordResetOtpAsync(string email, string otp, CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new InvalidOperationException("An internet connection is required to verify the code.");
        using var response = await httpClient.PostAsJsonAsync(
            ApiClientConfiguration.Routes.VerifyPasswordResetOtp, new { email, otp }, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadApiErrorMessageAsync(response, cancellationToken, "Verification failed."));
        var result = await response.Content.ReadFromJsonAsync<ResetTokenResponse>(JsonOptions, cancellationToken);
        if (string.IsNullOrWhiteSpace(result?.ResetToken))
            throw new InvalidOperationException("The server did not return a valid password reset session.");
        return result.ResetToken;
    }

    public async Task ResetPasswordAsync(string email, string resetToken, string password, string confirmPassword, CancellationToken cancellationToken = default)
    {
        if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            throw new InvalidOperationException("An internet connection is required to reset your password.");
        using var response = await httpClient.PostAsJsonAsync(
            ApiClientConfiguration.Routes.ResetPassword,
            new { email, resetToken, password, confirmPassword },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadApiErrorMessageAsync(response, cancellationToken, "Password reset failed."));
    }

    public async Task<string?> GetTokenAsync()
    {
        var token = await SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);
        if (string.IsNullOrWhiteSpace(token)) return null;
        var expiresText = await SecureStorage.Default.GetAsync(AccessTokenExpiresKey);
        if (DateTimeOffset.TryParse(expiresText, out var expiresAt) &&
            expiresAt <= DateTimeOffset.UtcNow.AddMinutes(2))
        {
            if (!await RefreshSessionAsync())
            {
                await ClearSessionAsync();
                throw new UnauthorizedAccessException("Your session has expired or was revoked. Please sign in again.");
            }
            token = await SecureStorage.Default.GetAsync(ApiClientConfiguration.AccessTokenStorageKey);
        }
        return token;
    }

    public async Task LogoutAsync()
    {
        string? token = null;
        try { token = await GetTokenAsync(); }
        catch (UnauthorizedAccessException) { /* Local credentials are still cleared below. */ }
        if (!string.IsNullOrWhiteSpace(token) && Connectivity.Current.NetworkAccess == NetworkAccess.Internet)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, ApiClientConfiguration.Routes.Logout);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var response = await httpClient.SendAsync(request);
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
        }
        await ClearSessionAsync();
    }

    private static async Task ClearSessionAsync()
    {
        SecureStorage.Default.Remove(ApiClientConfiguration.AccessTokenStorageKey);
        SecureStorage.Default.Remove(ApiClientConfiguration.RefreshTokenStorageKey);
        SecureStorage.Default.Remove(ApiClientConfiguration.OwnerIdStorageKey);
        SecureStorage.Default.Remove(CachedProfileKey);
        SecureStorage.Default.Remove(OfflineSessionExpiresKey);
        SecureStorage.Default.Remove(AccessTokenExpiresKey);
        SecureStorage.Default.Remove(OfflineSessionKey);
        await Task.CompletedTask;
    }

    private static async Task<string> ReadApiErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken,
        string fallbackMessage = "Registration failed. Please try again or contact support if the issue continues.")
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                foreach (var propertyName in new[] { "message", "detail", "title" })
                {
                    if (document.RootElement.TryGetProperty(propertyName, out var value) &&
                        value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
                        return value.GetString()!;
                }
            }
            catch (JsonException) { }
        }
        return response.StatusCode switch
        {
            System.Net.HttpStatusCode.Conflict => "An account with this email or mobile number already exists.",
            System.Net.HttpStatusCode.BadRequest => "The supplied details are invalid. Please check the fields.",
            System.Net.HttpStatusCode.ServiceUnavailable => "The service is temporarily unavailable. Please try again.",
            _ => fallbackMessage
        };
    }

    private static async Task StoreAuthenticatedSessionAsync(LoginResponse result)
    {
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.AccessTokenStorageKey, result.AccessToken);
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.RefreshTokenStorageKey, result.RefreshToken);
        await SecureStorage.Default.SetAsync(AccessTokenExpiresKey, result.ExpiresAtUtc.ToString("O"));
        await SecureStorage.Default.SetAsync(ApiClientConfiguration.OwnerIdStorageKey, result.User.OwnerId.ToString());
        await SecureStorage.Default.SetAsync(CachedProfileKey, JsonSerializer.Serialize(result.User, JsonOptions));
        await SecureStorage.Default.SetAsync(OfflineSessionExpiresKey, DateTimeOffset.UtcNow.Add(OfflineSessionLifetime).ToString("O"));
        SecureStorage.Default.Remove(OfflineSessionKey);
    }

    private sealed record LoginResponse(string AccessToken, string RefreshToken, string TokenType, DateTimeOffset ExpiresAtUtc, OwnerProfile User);
    private sealed record ResetTokenResponse(string ResetToken);
}