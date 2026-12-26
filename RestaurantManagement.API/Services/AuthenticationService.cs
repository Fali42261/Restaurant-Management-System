using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace SwapDigit.Api.Services;

public sealed class AuthenticationService(IConfiguration configuration) : IAuthenticationService
{
    public Task<LoginResult?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var configuredEmail = configuration["Authentication:BootstrapEmail"];
        var configuredPassword = configuration["Authentication:BootstrapPassword"];
        var signingKey = configuration["Authentication:JwtSigningKey"];

        if (string.IsNullOrWhiteSpace(configuredEmail) ||
            string.IsNullOrWhiteSpace(configuredPassword) ||
            string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException(
                "Authentication is not configured. Set Authentication__BootstrapEmail, Authentication__BootstrapPassword and Authentication__JwtSigningKey.");
        }

        if (!string.Equals(email?.Trim(), configuredEmail.Trim(), StringComparison.OrdinalIgnoreCase) ||
            !FixedTimeEquals(password ?? string.Empty, configuredPassword))
        {
            return Task.FromResult<LoginResult?>(null);
        }

        var issuer = configuration["Authentication:Issuer"] ?? "SwapDigit";
        var audience = configuration["Authentication:Audience"] ?? "SwapDigit.UI";
        var expires = DateTimeOffset.UtcNow.AddHours(8);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, configuredEmail),
            new Claim(JwtRegisteredClaimNames.Email, configuredEmail),
            new Claim(ClaimTypes.Role, "Admin")
        };
        var token = new JwtSecurityToken(issuer, audience, claims,
            notBefore: DateTime.UtcNow, expires: expires.UtcDateTime, signingCredentials: credentials);
        var encoded = new JwtSecurityTokenHandler().WriteToken(token);

        return Task.FromResult<LoginResult?>(new LoginResult(encoded, "Bearer", expires, configuredEmail, "Admin"));
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length &&
               System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
