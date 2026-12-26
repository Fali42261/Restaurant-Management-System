using System.Text.Json;

namespace SwapDigit.Application.Sync;

public sealed record SyncOperation(
    Guid OperationId,
    string DeviceId,
    string EntityType,
    string EntityId,
    string Operation,
    JsonElement Payload,
    DateTimeOffset OccurredAtUtc);

public sealed record SyncPushRequest(IReadOnlyList<SyncOperation> Operations);

public sealed record SyncOperationResult(Guid OperationId, string Status);

public sealed record SyncPushResponse(
    int Received,
    int Accepted,
    int AlreadyProcessed,
    IReadOnlyList<SyncOperationResult> Results,
    DateTimeOffset ProcessedAtUtc);

public sealed record SyncPullChange(long Cursor, Guid OperationId, string DeviceId, string EntityType,
    string EntityId, string Operation, JsonElement Payload, DateTimeOffset OccurredAtUtc);
public sealed record SyncPullResponse(IReadOnlyList<SyncPullChange> Changes, long NextCursor, bool HasMore);
