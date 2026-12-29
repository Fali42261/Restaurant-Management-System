namespace RestaurantManagement.UI2.Services;

public interface IAuthenticationService
{
    Task<bool> LoginAsync(string identifier, string password, CancellationToken cancellationToken = default);
    Task<bool> RegisterOwnerAsync(RegisterOwnerInput input, CancellationToken cancellationToken = default);
    Task<bool> ContinueOfflineAsync(CancellationToken cancellationToken = default);
    Task<bool> RestoreSessionAsync(CancellationToken cancellationToken = default);
    Task<bool> RefreshSessionAsync(CancellationToken cancellationToken = default);
    Task<OwnerProfile?> GetProfileAsync(CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(string identifier, string currentPassword, string newPassword, string confirmPassword, CancellationToken cancellationToken = default);
    Task RequestPasswordResetOtpAsync(string email, CancellationToken cancellationToken = default);
    Task<string> VerifyPasswordResetOtpAsync(string email, string otp, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(string email, string resetToken, string password, string confirmPassword, CancellationToken cancellationToken = default);
    Task LogoutAsync();
    Task<string?> GetTokenAsync();
}

public sealed record RegisterOwnerInput(string FullName, string Email, string MobileNumber, string Password);
public sealed record OwnerProfile(Guid OwnerId, string FullName, string Email, string MobileNumber, string Initials);
