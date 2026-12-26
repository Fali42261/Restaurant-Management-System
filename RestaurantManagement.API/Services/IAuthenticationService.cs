namespace SwapDigit.Api.Services;

public interface IAuthenticationService
{
    Task<LoginResult?> LoginAsync(string email, string password, CancellationToken cancellationToken);
}

public sealed record LoginResult(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc,
    string Email, string Role);
