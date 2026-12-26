using SwapDigit.Application.Sync;

namespace SwapDigit.Application.Abstractions.Persistence;

public interface ISyncRepository
{
    Task<bool> StoreIfNewAsync(SyncOperation operation, Guid ownerId, CancellationToken cancellationToken = default);
    Task ApplyPosOrderAsync(SyncOperation operation, Guid ownerId, CancellationToken cancellationToken = default);
    Task ApplyKotStatusAsync(SyncOperation operation, Guid ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SyncPullChange>> GetChangesAsync(Guid ownerId, long afterCursor, int take, CancellationToken cancellationToken = default);
}
