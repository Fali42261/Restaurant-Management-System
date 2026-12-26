namespace SwapDigit.Api.Services;

public interface IAuthenticationService
{
    Task<AuthenticationResult> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken cancellationToken);
    Task<AuthenticationResult?> LoginAsync(string identifier, string password, CancellationToken cancellationToken);
    Task<OwnerProfile?> GetProfileAsync(Guid ownerId, CancellationToken cancellationToken);
    Task UpdateProfileImageAsync(Guid ownerId, byte[] image, CancellationToken cancellationToken);
    Task ChangePasswordAsync(Guid ownerId, ChangePasswordRequest request, CancellationToken cancellationToken);
}

public sealed record RegisterOwnerRequest(string FullName, string Email, string MobileNumber, string Password);
public sealed record LoginRequest(string Identifier, string Password);
public sealed record ChangePasswordRequest(string Identifier, string CurrentPassword, string NewPassword, string ConfirmPassword);
public sealed record OwnerProfile(Guid OwnerId, string FullName, string Email, string MobileNumber, string Initials, string? ProfileImageBase64);
public sealed record AuthenticationResult(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc, OwnerProfile User);