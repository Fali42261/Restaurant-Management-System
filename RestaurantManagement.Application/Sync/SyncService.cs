using System.Text.Json;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Application.Configuration;

namespace SwapDigit.Application.Sync;

public sealed class SyncService(IUnitOfWork unitOfWork, ISyncRepository repository) : ISyncService
{
    public async Task<SyncPushResponse> PushAsync(SyncPushRequest request, Guid ownerId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Operations is null || request.Operations.Count < 1 || request.Operations.Count > ApiConfiguration.Defaults.MaximumSyncBatchSize)
            throw new ArgumentException($"A sync batch must contain between 1 and {ApiConfiguration.Defaults.MaximumSyncBatchSize} operations.", nameof(request));

        Validate(request.Operations);

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var results = new List<SyncOperationResult>(request.Operations.Count);
            var accepted = 0;
            var duplicates = 0;

            foreach (var operation in request.Operations)
            {
                var isNew = await repository.StoreIfNewAsync(operation, ownerId, cancellationToken);
                if (isNew && operation.EntityType == "PosOrder" && operation.Operation == "CreateOrder")
                    await repository.ApplyPosOrderAsync(operation, ownerId, cancellationToken);
                if (isNew)
                {
                    accepted++;
                    results.Add(new SyncOperationResult(operation.OperationId, "accepted"));
                }
                else
                {
                    duplicates++;
                    results.Add(new SyncOperationResult(operation.OperationId, "already-processed"));
                }
            }

            await unitOfWork.CommitAsync(cancellationToken);
            return new SyncPushResponse(request.Operations.Count, accepted, duplicates, results, DateTimeOffset.UtcNow);
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static void Validate(IReadOnlyList<SyncOperation> operations)
    {
        if (operations.Any(x => x.OperationId == Guid.Empty ||
            string.IsNullOrWhiteSpace(x.DeviceId) || x.DeviceId.Length > 100 ||
            string.IsNullOrWhiteSpace(x.EntityType) || x.EntityType.Length > 100 ||
            string.IsNullOrWhiteSpace(x.EntityId) || x.EntityId.Length > 100 ||
            string.IsNullOrWhiteSpace(x.Operation) || x.Operation.Length > 50 ||
            x.Payload.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null))
            throw new ArgumentException("Every operation requires an id, device, entity type, entity id, operation name and JSON payload.");

        if (operations.Select(x => x.OperationId).Distinct().Count() != operations.Count)
            throw new ArgumentException("A batch cannot contain duplicate operation IDs.");
    }
}

public interface ISyncService
{
    Task<SyncPushResponse> PushAsync(SyncPushRequest request, Guid ownerId, CancellationToken cancellationToken);
}
