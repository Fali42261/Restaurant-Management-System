namespace RestaurantManagement.UI2.Services;

public interface IAuthenticationService
{
    Task<bool> LoginAsync(string email, string password, CancellationToken cancellationToken = default);
    Task LogoutAsync();
    Task<string?> GetTokenAsync();
}
