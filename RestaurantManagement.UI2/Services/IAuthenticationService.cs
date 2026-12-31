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
    Task ResetPasswordAsync(string email, string password, string confirmPassword, CancellationToken cancellationToken = default);
    Task LogoutAsync();
    Task<string?> GetTokenAsync();
}

public sealed record RegisterOwnerInput(string FullName, string Email, string MobileNumber, string Password);
public sealed record OwnerProfile(Guid OwnerId, string FullName, string Email, string MobileNumber, string Initials)
{
    public string AvatarInitials
    {
        get
        {
            var nameParts = (FullName ?? string.Empty)
                .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (nameParts.Length == 0) return "?";
            if (nameParts.Length == 1)
                return nameParts[0].Length > 1
                    ? nameParts[0][..2].ToUpperInvariant()
                    : nameParts[0].ToUpperInvariant();

            return string.Concat(nameParts[0][0], nameParts[^1][0]).ToUpperInvariant();
        }
    }
}
