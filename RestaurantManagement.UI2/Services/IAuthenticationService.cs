namespace RestaurantManagement.UI2.Services;

public interface IAuthenticationService
{
    Task<bool> LoginAsync(string identifier, string password, CancellationToken cancellationToken = default);
    Task UploadProfileImageAsync(Stream imageStream, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task LogoutAsync();
    Task<string?> GetTokenAsync();
}