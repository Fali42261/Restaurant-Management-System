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
    byte[]? ProfileImage = null);

public interface IOwnerAccountRepository
{
    Task CreateAsync(OwnerAccount owner, CancellationToken cancellationToken = default);
    Task<OwnerAccount?> GetByIdentifierAsync(string normalizedIdentifier, CancellationToken cancellationToken = default);
    Task<OwnerAccount?> GetByIdAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task UpdatePasswordAsync(Guid ownerId, string passwordHash, CancellationToken cancellationToken = default);
    Task UpdateProfileImageAsync(Guid ownerId, byte[] image, CancellationToken cancellationToken = default);
}