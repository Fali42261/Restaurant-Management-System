using SwapDigit.Application.Sync;

namespace SwapDigit.Application.Abstractions.Persistence;

public interface ISyncRepository
{
    Task<bool> StoreIfNewAsync(SyncOperation operation, CancellationToken cancellationToken = default);
}
