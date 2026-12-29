namespace SwapDigit.Api.Services;

public interface IAuthenticationService
{
    Task<AuthenticationResult> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken cancellationToken);
    Task<AuthenticationResult?> LoginAsync(string identifier, string password, CancellationToken cancellationToken);
    Task<AuthenticationResult?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task<OwnerProfile?> GetProfileAsync(Guid ownerId, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid ownerId, ChangePasswordRequest request, CancellationToken cancellationToken);
    Task RequestPasswordResetOtpAsync(string email, CancellationToken cancellationToken);
    Task<string?> VerifyPasswordResetOtpAsync(VerifyPasswordResetOtpRequest request, CancellationToken cancellationToken);
    Task CompletePasswordResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task RevokeSessionsAsync(Guid ownerId, CancellationToken cancellationToken);
}

public sealed record RegisterOwnerRequest(string FullName, string Email, string MobileNumber, string Password);
public sealed record LoginRequest(string Identifier, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record ChangePasswordRequest(string Identifier, string CurrentPassword, string NewPassword, string ConfirmPassword);
public sealed record RequestPasswordResetOtpRequest(string Email);
public sealed record VerifyPasswordResetOtpRequest(string Email, string Otp);
public sealed record ResetPasswordRequest(string Email, string ResetToken, string Password, string ConfirmPassword);
public sealed record OwnerProfile(Guid OwnerId, string FullName, string Email, string MobileNumber, string Initials);
public sealed record AuthenticationResult(string AccessToken, string RefreshToken, string TokenType, DateTimeOffset ExpiresAtUtc, OwnerProfile User);