using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Api.Services;

public sealed class AuthenticationService(
    IOwnerAccountRepository owners,
    IConfiguration configuration,
    IEmailSender? emailSender = null,
    ILogger<AuthenticationService>? logger = null) : IAuthenticationService
{
    private readonly PasswordHasher<OwnerAccount> _passwordHasher = new();

    public async Task<AuthenticationResult> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken cancellationToken)
    {
        ValidateOwner(request);
        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();
        var mobile = NormalizeMobile(request.MobileNumber);
        var owner = new OwnerAccount(Guid.NewGuid(), request.FullName.Trim(), email, normalizedEmail,
            request.MobileNumber.Trim(), mobile, string.Empty, true);
        owner = owner with { PasswordHash = _passwordHasher.HashPassword(owner, request.Password) };
        await owners.CreateAsync(owner, cancellationToken);
        return await IssueTokensAsync(owner, cancellationToken);
    }

    public async Task<AuthenticationResult?> LoginAsync(string identifier, string password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password)) return null;
        var owner = await owners.GetByIdentifierAsync(NormalizeIdentifier(identifier), cancellationToken);
        if (owner is null || !owner.IsActive) return null;
        var verification = _passwordHasher.VerifyHashedPassword(owner, owner.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed) return null;
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            await owners.UpdatePasswordAsync(owner.OwnerId, _passwordHasher.HashPassword(owner, password), cancellationToken);
            owner = await owners.GetByIdAsync(owner.OwnerId, cancellationToken)
                ?? throw new InvalidOperationException("Owner account disappeared during password hash upgrade.");
        }
        return await IssueTokensAsync(owner, cancellationToken);
    }

    public async Task<AuthenticationResult?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length > 512) return null;

        var replacementToken = CreateRefreshToken();
        var replacementExpiresAt = DateTimeOffset.UtcNow.AddDays(ApiConfiguration.Defaults.RefreshTokenLifetimeDays);
        var owner = await owners.RotateRefreshTokenAsync(HashRefreshToken(refreshToken),
            HashRefreshToken(replacementToken), replacementExpiresAt, cancellationToken);
        if (owner is null || !owner.IsActive) return null;
        return CreateAuthenticationResult(owner, replacementToken);
    }

    public async Task<OwnerProfile?> GetProfileAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var owner = await owners.GetByIdAsync(ownerId, cancellationToken);
        return owner is null || !owner.IsActive ? null : ToProfile(owner);
    }

    public async Task ChangePasswordAsync(Guid ownerId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.CurrentPassword))
            throw new UnauthorizedAccessException("Account email/mobile and current password are required.");

        if (string.IsNullOrWhiteSpace(request.NewPassword) ||
            !string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            throw new ArgumentException("New password and confirm password must match.");
        ValidatePassword(request.NewPassword);
        var owner = await owners.GetByIdAsync(ownerId, cancellationToken)
            ?? throw new KeyNotFoundException("Owner account was not found.");
        var identifier = NormalizeIdentifier(request.Identifier);
        if (identifier != owner.NormalizedEmail && identifier != owner.NormalizedMobileNumber)
            throw new UnauthorizedAccessException("The email or mobile number does not match the signed-in account.");
        if (_passwordHasher.VerifyHashedPassword(owner, owner.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            throw new UnauthorizedAccessException("Current password is incorrect.");
        await owners.UpdatePasswordAsync(owner.OwnerId, _passwordHasher.HashPassword(owner, request.NewPassword), cancellationToken);
    }

    public async Task RequestPasswordResetOtpAsync(string email, CancellationToken cancellationToken)
    {
        email = email?.Trim() ?? string.Empty;
        if (email.Length > 256 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("Enter a valid email address.");

        var otp = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
        var now = DateTimeOffset.UtcNow;
        var owner = await owners.CreatePasswordResetOtpAsync(email.ToUpperInvariant(), HashOtp(email, otp),
            now.AddMinutes(10), now, cancellationToken);

        // The same response is returned whether the account exists or not.
        if (owner is null) return;

        var html = $@"<div style=""font-family:Arial,sans-serif;max-width:520px"">
            <h2>SwapDigit password reset</h2>
            <p>Hello {System.Net.WebUtility.HtmlEncode(owner.FullName)},</p>
            <p>Your password reset verification code is:</p>
            <div style=""font-size:28px;font-weight:bold;letter-spacing:8px"">{otp}</div>
            <p>This code expires in 10 minutes. If you did not request this, you can ignore this email.</p>
          </div>";
        try
        {
            if (emailSender is null)
                throw new InvalidOperationException("Email delivery is not configured on the API.");
            await emailSender.SendAsync(owner.Email, "SwapDigit password reset code", html, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            // Keep the public response identical for existing and unknown email addresses.
            logger?.LogError(ex, "Password reset OTP email delivery failed.");
        }
    }

    public async Task<string?> VerifyPasswordResetOtpAsync(VerifyPasswordResetOtpRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        var otp = request.Otp?.Trim() ?? string.Empty;
        if (email.Length > 256 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("Enter a valid email address.");
        if (otp.Length != 6 || !otp.All(char.IsDigit))
            throw new ArgumentException("Enter the 6-digit verification code.");

        var resetToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var now = DateTimeOffset.UtcNow;
        var verified = await owners.VerifyPasswordResetOtpAsync(email.ToUpperInvariant(), HashOtp(email, otp),
            HashRefreshToken(resetToken), now, now.AddMinutes(10), cancellationToken);
        return verified ? resetToken : null;
    }

    public async Task CompletePasswordResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        if (email.Length > 256 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("Enter a valid email address.");
        if (string.IsNullOrWhiteSpace(request.ResetToken) || request.ResetToken.Length > 256)
            throw new ArgumentException("Verify your email OTP before resetting the password.");
        if (string.IsNullOrWhiteSpace(request.Password) ||
            !string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            throw new ArgumentException("Password and confirm password must match.");

        ValidatePassword(request.Password);
        var owner = await owners.GetByIdentifierAsync(email.ToUpperInvariant(), cancellationToken);
        if (owner is null || !owner.IsActive)
            throw new ArgumentException("The password reset request is invalid or expired.");
        var passwordHash = _passwordHasher.HashPassword(owner, request.Password);
        var completed = await owners.CompletePasswordResetAsync(email.ToUpperInvariant(),
            HashRefreshToken(request.ResetToken), passwordHash, DateTimeOffset.UtcNow, cancellationToken);
        if (!completed)
            throw new ArgumentException("The password reset request is invalid or expired. Request a new OTP.");
    }

    private string HashOtp(string email, string otp)
    {
        var key = Encoding.UTF8.GetBytes(configuration[ApiConfiguration.Keys.JwtSigningKey]
            ?? throw new InvalidOperationException("JWT signing key is not configured."));
        using var hmac = new HMACSHA256(key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant() + ":" + otp)));
    }

    public Task RevokeSessionsAsync(Guid ownerId, CancellationToken cancellationToken) =>
        owners.RevokeSessionsAsync(ownerId, cancellationToken);

    private async Task<AuthenticationResult> IssueTokensAsync(OwnerAccount owner, CancellationToken cancellationToken)
    {
        var refreshToken = CreateRefreshToken();
        var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(ApiConfiguration.Defaults.RefreshTokenLifetimeDays);
        await owners.CreateRefreshTokenAsync(owner.OwnerId, HashRefreshToken(refreshToken), refreshExpiresAt, cancellationToken);
        return CreateAuthenticationResult(owner, refreshToken);
    }

    private AuthenticationResult CreateAuthenticationResult(OwnerAccount owner, string refreshToken)
    {
        var signingKey = configuration[ApiConfiguration.Keys.JwtSigningKey]
            ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var issuer = configuration[ApiConfiguration.Keys.Issuer] ?? ApiConfiguration.Defaults.Issuer;
        var audience = configuration[ApiConfiguration.Keys.Audience] ?? ApiConfiguration.Defaults.Audience;
        var expires = DateTimeOffset.UtcNow.AddMinutes(ApiConfiguration.Defaults.JwtLifetimeMinutes);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, owner.OwnerId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, owner.OwnerId.ToString()),
            new Claim(ClaimTypes.Name, owner.FullName),
            new Claim(JwtRegisteredClaimNames.Email, owner.Email),
            new Claim("mobile_number", owner.MobileNumber),
            new Claim("token_version", owner.TokenVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Role, "Owner")
        };
        var token = new JwtSecurityToken(issuer, audience, claims, notBefore: DateTime.UtcNow,
            expires: expires.UtcDateTime, signingCredentials: credentials);
        return new AuthenticationResult(new JwtSecurityTokenHandler().WriteToken(token),
            refreshToken, "Bearer", expires, ToProfile(owner));
    }

    private static string CreateRefreshToken() =>
        Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));

    private static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static OwnerProfile ToProfile(OwnerAccount owner) =>
        new(owner.OwnerId, owner.FullName, owner.Email, owner.MobileNumber, CreateInitials(owner.FullName));

    private static string CreateInitials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Concat(parts.Take(2).Select(part => char.ToUpperInvariant(part[0])));
    }

    private static string NormalizeIdentifier(string identifier)
    {
        var value = identifier.Trim();
        return value.Contains('@') ? value.ToUpperInvariant() : NormalizeMobile(value);
    }

    private static string NormalizeMobile(string mobile)
    {
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        if (digits.Length == 14 && digits.StartsWith("0091", StringComparison.Ordinal)) return digits[4..];
        if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal)) return digits[2..];
        return digits;
    }

    private static void ValidateOwner(RegisterOwnerRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length is < 2 or > 150)
            throw new ArgumentException("Full name must contain between 2 and 150 characters.");

        var email = request.Email?.Trim() ?? string.Empty;
        if (email.Length > 256 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new ArgumentException("A valid email address is required (maximum 256 characters).");

        var mobile = request.MobileNumber?.Trim() ?? string.Empty;
        var hasOnlyAllowedCharacters = mobile.All(ch =>
            char.IsDigit(ch) || ch is '+' or '-' or '(' or ')' or ' ');
        var plusIsValid = mobile.Count(ch => ch == '+') <= 1 &&
            (mobile.IndexOf('+') < 0 || mobile.IndexOf('+') == 0);
        var mobileDigits = NormalizeMobile(mobile);
        if (!hasOnlyAllowedCharacters || !plusIsValid || mobileDigits.Length is < 10 or > 15)
            throw new ArgumentException("Enter a valid mobile number with 10 to 15 digits.");

        ValidatePassword(request.Password);
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 ||
            !password.Any(char.IsUpper) || !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) || !password.Any(ch => !char.IsLetterOrDigit(ch)))
            throw new ArgumentException("Password must be at least 8 characters and include uppercase, lowercase, number and special character.");
    }
}