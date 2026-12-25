using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RestaurantManagement.API.Configuration;
using RestaurantManagement.API.Common.Constants;
using RestaurantManagement.API.Modules.Auth.DataAccess;
using RestaurantManagement.API.Models;
using RestaurantManagement.API.Modules.Auth.Services;

namespace RestaurantManagement.API.Modules.Auth.Services;

public sealed class AuthBusinessLogic(
    AuthDataAccess data, IPasswordHasher<string> hasher, IOptions<AppSettings> options,
    EmailService email, ILogger<AuthBusinessLogic> logger)
{
    private readonly AppSettings _settings = options.Value;
    private int MinimumPasswordLength => Math.Max(AuthConstants.MinimumPasswordLength, _settings.Business.PasswordMinimumLength);

    private async Task<AuthResult> RegisterOwnerCoreAsync(OwnerRegistration request)
    {
        var name = request.FullName?.Trim();
        var mail = request.Email?.Trim().ToLowerInvariant();
        var mobile = request.MobileNumber?.Trim();
        var restaurantName = request.RestaurantName?.Trim();

        if (string.IsNullOrWhiteSpace(name) || name.Length > AuthConstants.FullNameMaxLength)
            return Bad(400, $"Full name is required and must be {AuthConstants.FullNameMaxLength} characters or fewer.");
        if (string.IsNullOrWhiteSpace(restaurantName) || restaurantName.Length > AuthConstants.RestaurantNameMaxLength)
            return Bad(400, $"Restaurant name is required and must be {AuthConstants.RestaurantNameMaxLength} characters or fewer.");
        if (string.IsNullOrWhiteSpace(mail) || !System.Net.Mail.MailAddress.TryCreate(mail, out _))
            return Bad(400, "Enter a valid email address.");
        if (!ValidMobile(mobile))
            return Bad(400, "Enter a valid mobile number.");
        if (!StrongPassword(request.Password))
            return Bad(400, PasswordMessage());

        // Email is the stable PasswordHasher purpose because SQL generates the INT IDENTITY UserId.
        var hash = hasher.HashPassword(mail, request.Password);
        var stored = await data.RegisterOwnerAsync(name, mail, mobile!, hash, restaurantName);
        if (!stored.Success)
            return Bad(409, string.IsNullOrWhiteSpace(stored.Message)
                ? "Email or mobile number is already registered."
                : stored.Message);

        logger.LogInformation("Owner registration completed. UserId={UserId}", stored.UserId);
        return new(true, 201,
            new { userId = stored.UserId, restaurantId = stored.RestaurantId, subscriptionId = stored.SubscriptionId, role = "Owner" },
            "Owner account, restaurant and free trial created successfully.");
    }

    private async Task<AuthResult> LoginCoreAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.EmailOrMobile) || string.IsNullOrWhiteSpace(request.Password))
            return Bad(400, "Email/mobile and password are required.");

        var identifier = request.EmailOrMobile.Trim();
        var rows = await data.LoginUserAsync(identifier);
        if (rows.Count == 0 || !Bool(rows[0], "IsActive"))
            return LoginRejected();

        var user = rows[0];
        var userId = Int(T(user, "UserId"));
        var email = T(user, "Email");
        if (userId <= 0 || hasher.VerifyHashedPassword(email, T(user, "PasswordHash"), request.Password) == PasswordVerificationResult.Failed)
            return LoginRejected();

        var restaurants = await data.GetRestaurantsAsync(userId);
        var refresh = NewToken();
        var now = DateTime.UtcNow;
        await data.CreateRefreshTokenAsync(userId, Hash(refresh), now.AddDays(_settings.Jwt.RefreshTokenDays));

        int? restaurantId = NullableInt(user, "RestaurantId");
        var restaurantName = N(user, "RestaurantName");
        var access = CreateJwt(userId, T(user, "FullName"), email, T(user, "Role"), restaurantId, restaurantName, now);

        logger.LogInformation("Login successful. UserId={UserId}", userId);
        return Ok(new
        {
            accessToken = access,
            refreshToken = refresh,
            expiresIn = _settings.Jwt.AccessTokenMinutes * 60,
            user = new { userId, fullName = T(user, "FullName"), email, mobileNumber = T(user, "MobileNumber"), role = T(user, "Role") },
            restaurants
        }, "Login successful.");
    }

    private async Task<AuthResult> ChangePasswordCoreAsync(int userId, ChangePasswordRequest request)
    {
        var mail = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(mail) || !System.Net.Mail.MailAddress.TryCreate(mail, out _))
            return Bad(400, "Enter a valid email address.");
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || !StrongPassword(request.NewPassword))
            return Bad(400, PasswordMessage());

        var account = await data.GetUserIdByEmailAsync(mail);
        if (account.Count == 0 || Int(T(account[0], "UserId")) != userId)
            return Bad(400, "Email does not match the signed-in account.");

        var rows = await data.GetPasswordRecordAsync(userId);
        if (rows.Count == 0 || hasher.VerifyHashedPassword(mail, T(rows[0], "PasswordHash"), request.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Change password rejected. UserId={UserId}", userId);
            return Bad(400, "Current password is incorrect.");
        }

        var changed = await data.ChangePasswordAsync(userId, mail, hasher.HashPassword(mail, request.NewPassword));
        if (changed.Count == 0 || !changed[0].TryGetValue("RowsAffected", out var affected) || Convert.ToInt32(affected) != 1)
            return Bad(409, "Password could not be changed. Please retry.");

        logger.LogInformation("Password changed; refresh sessions revoked. UserId={UserId}", userId);
        return Ok(null, "Password changed. Please sign in again.");
    }

    private async Task<AuthResult> ForgotPasswordCoreAsync(ForgotPasswordRequest request)
    {
        var mail = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(mail) || !System.Net.Mail.MailAddress.TryCreate(mail, out _))
            return Ok(null, "If the account exists, a reset code will be sent.");

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var rows = await data.StartPasswordResetAsync(mail, Hash(code));
        if (rows.Count > 0 && Bool(rows[0], "CanSend"))
        {
            try
            {
                await email.SendAsync(mail, "swapDigit password reset", $"Your password reset code is {code}. It expires in 10 minutes.");
                logger.LogInformation("Password reset email sent.");
            }
            catch (Exception ex) { logger.LogError(ex, "Password reset email delivery failed."); }
        }
        logger.LogInformation("Forgot-password request processed. AccountMatched={AccountMatched}", rows.Count > 0 && Bool(rows[0], "Found"));
        return Ok(null, "If the account exists, a reset code will be sent.");
    }

    private async Task<AuthResult> ResetPasswordCoreAsync(ResetPasswordRequest request)
    {
        var mail = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(mail) || !System.Net.Mail.MailAddress.TryCreate(mail, out _) ||
            string.IsNullOrWhiteSpace(request.Code) || !StrongPassword(request.NewPassword))
            return Bad(400, "Reset code is invalid or expired, or the new password does not meet policy.");

        var account = await data.GetUserIdByEmailAsync(mail);
        if (account.Count == 0)
            return Bad(400, "Reset code is invalid or expired.");

        var rows = await data.ResetPasswordAsync(mail, Hash(request.Code.Trim()), hasher.HashPassword(mail, request.NewPassword));
        if (rows.Count == 0 || !Bool(rows[0], "Success"))
        {
            logger.LogWarning("Password reset rejected. Reason=InvalidOrExpiredCode");
            return Bad(400, "Reset code is invalid or expired.");
        }

        logger.LogInformation("Password reset completed; refresh sessions revoked.");
        return Ok(null, "Password reset successful. Please sign in again.");
    }

    private async Task<AuthResult> RefreshCoreAsync(RefreshTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Bad(401, "Refresh token is invalid or expired.");

        var refresh = NewToken();
        var now = DateTime.UtcNow;
        var rows = await data.RotateRefreshTokenAsync(Hash(request.RefreshToken), Hash(refresh), now.AddDays(_settings.Jwt.RefreshTokenDays));
        if (rows.Count == 0 || !Bool(rows[0], "Success"))
        {
            logger.LogWarning("Refresh-token rotation rejected.");
            return Bad(401, "Refresh token is invalid, expired or already used.");
        }

        var row = rows[0];
        var userId = Int(T(row, "UserId"));
        int? restaurantId = NullableInt(row, "RestaurantId");
        var access = CreateJwt(userId, T(row, "FullName"), T(row, "Email"), T(row, "Role"), restaurantId, N(row, "RestaurantName"), now);
        logger.LogInformation("Refresh token rotated. UserId={UserId} RestaurantScoped={RestaurantScoped}", userId, restaurantId.HasValue);
        return Ok(new { accessToken = access, refreshToken = refresh, expiresIn = _settings.Jwt.AccessTokenMinutes * 60, restaurantId });
    }

    private async Task<AuthResult> MeCoreAsync(int userId)
    {
        var rows = await data.GetMeAsync(userId);
        if (rows.Count == 0) return Bad(404, "User account was not found.");
        logger.LogDebug("Current-user profile retrieved. UserId={UserId}", userId);
        return Ok(rows[0]);
    }

    private async Task<AuthResult> LogoutCoreAsync(int userId)
    {
        await data.LogoutAsync(userId);
        logger.LogInformation("Logout completed; refresh sessions revoked. UserId={UserId}", userId);
        return Ok(null, "Logged out.");
    }

    public Task<AuthResult> RegisterOwnerAsync(OwnerRegistration request) =>
        ExecuteSafelyAsync(nameof(RegisterOwnerAsync), () => RegisterOwnerCoreAsync(request));
    public Task<AuthResult> LoginAsync(LoginRequest request) =>
        ExecuteSafelyAsync(nameof(LoginAsync), () => LoginCoreAsync(request));
    public Task<AuthResult> ChangePasswordAsync(int userId, ChangePasswordRequest request) =>
        ExecuteSafelyAsync(nameof(ChangePasswordAsync), () => ChangePasswordCoreAsync(userId, request));
    public Task<AuthResult> ForgotPasswordAsync(ForgotPasswordRequest request) =>
        ExecuteSafelyAsync(nameof(ForgotPasswordAsync), () => ForgotPasswordCoreAsync(request));
    public Task<AuthResult> ResetPasswordAsync(ResetPasswordRequest request) =>
        ExecuteSafelyAsync(nameof(ResetPasswordAsync), () => ResetPasswordCoreAsync(request));
    public Task<AuthResult> RefreshAsync(RefreshTokenRequest request) =>
        ExecuteSafelyAsync(nameof(RefreshAsync), () => RefreshCoreAsync(request));
    public Task<AuthResult> MeAsync(int userId) =>
        ExecuteSafelyAsync(nameof(MeAsync), () => MeCoreAsync(userId));
    public Task<AuthResult> LogoutAsync(int userId) =>
        ExecuteSafelyAsync(nameof(LogoutAsync), () => LogoutCoreAsync(userId));

    private async Task<AuthResult> ExecuteSafelyAsync(string operation, Func<Task<AuthResult>> action)
    {
        try { return await action(); }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Auth operation cancelled. Operation={Operation}", operation);
            return Bad(408, "The request was cancelled. Please try again.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Auth operation failed. Operation={Operation}", operation);
            return Bad(500, "An unexpected error occurred while processing the authentication request.");
        }
    }

    private string CreateJwt(int userId, string name, string mail, string role, int? restaurantId, string? restaurantName, DateTime now)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, mail),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, name),
            new(ClaimTypes.Role, role)
        };
        if (restaurantId.HasValue)
        {
            claims.Add(new Claim("restaurant_id", restaurantId.Value.ToString()));
            claims.Add(new Claim("restaurant_name", restaurantName ?? string.Empty));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Jwt.SigningKey));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            _settings.Jwt.Issuer, _settings.Jwt.Audience, claims, now,
            now.AddMinutes(_settings.Jwt.AccessTokenMinutes),
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }

    private bool StrongPassword(string? password) =>
        !string.IsNullOrWhiteSpace(password) && password.Length >= MinimumPasswordLength &&
        password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit) &&
        password.Any(c => !char.IsLetterOrDigit(c));

    private string PasswordMessage() =>
        $"Password must be at least {MinimumPasswordLength} characters and include uppercase, lowercase, number and symbol.";

    private static bool ValidMobile(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim();
        if (normalized.StartsWith('+')) normalized = normalized[1..];
        return normalized.Length is >= 10 and <= 15 && normalized.All(char.IsDigit);
    }

    private static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    private string Hash(string value)
    {
        var key = Encoding.UTF8.GetBytes(_settings.Jwt.SigningKey);
        return Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(value)));
    }

    private static int Int(string value) => int.TryParse(value, out var result) ? result : 0;
    private static int? NullableInt(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null && int.TryParse(value.ToString(), out var result) ? result : null;
    private static string T(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) ? value?.ToString() ?? string.Empty : string.Empty;
    private static string? N(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) ? value?.ToString() : null;
    private static bool Bool(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null && Convert.ToBoolean(value);

    private static AuthResult LoginRejected() =>
        new(false, 401, null, "We couldn’t sign you in. Check your email/mobile number and password, then try again.");
    private static AuthResult Bad(int status, string message) => new(false, status, null, message);
    private static AuthResult Ok(object? data, string message = "Success") => new(true, 200, data, message);
}

public sealed record AuthResult(bool Success, int StatusCode, object? Data, string Message);
