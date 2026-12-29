namespace SwapDigit.Application.Abstractions.Persistence;

public sealed record OwnerAccount(
    Guid OwnerId,
    string FullName,
    string Email,
    string NormalizedEmail,
    string MobileNumber,
    string NormalizedMobileNumber,
    string PasswordHash,
    bool IsActive,
    int TokenVersion = 0);

public interface IOwnerAccountRepository
{
    Task CreateAsync(OwnerAccount owner, CancellationToken cancellationToken = default);
    Task<OwnerAccount?> GetByIdentifierAsync(string normalizedIdentifier, CancellationToken cancellationToken = default);
    Task<OwnerAccount?> GetByIdAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task UpdatePasswordAsync(Guid ownerId, string passwordHash, CancellationToken cancellationToken = default);
    Task RevokeSessionsAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task CreateRefreshTokenAsync(Guid ownerId, string tokenHash, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default);
    Task<OwnerAccount?> RotateRefreshTokenAsync(string currentTokenHash, string replacementTokenHash, DateTimeOffset replacementExpiresAtUtc, CancellationToken cancellationToken = default);
    Task<OwnerAccount?> CreatePasswordResetOtpAsync(string normalizedEmail, string otpHash, DateTimeOffset otpExpiresAtUtc, DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.FromResult<OwnerAccount?>(null);
    Task<bool> VerifyPasswordResetOtpAsync(string normalizedEmail, string otpHash, string resetTokenHash, DateTimeOffset nowUtc, DateTimeOffset resetTokenExpiresAtUtc, CancellationToken cancellationToken = default) => Task.FromResult(false);
    Task<bool> CompletePasswordResetAsync(string normalizedEmail, string resetTokenHash, string passwordHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.FromResult(false);
}