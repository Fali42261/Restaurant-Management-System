using System.Text.Json;
using RestaurantManagement.UI2.Models;
namespace RestaurantManagement.UI2.Services;
public sealed class OfflineQueue(ILocalDatabase database) : IOfflineQueue
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int take = 100, CancellationToken cancellationToken = default) =>
        database.GetPendingOutboxAsync(take, cancellationToken);
    public async Task QueueAsync(string aggregateType, string aggregateId, string operation, object payload, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aggregateType);
        ArgumentException.ThrowIfNullOrWhiteSpace(aggregateId);
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        ArgumentNullException.ThrowIfNull(payload);
        await database.InsertOutboxAsync(new OutboxMessage
        {
            AggregateType = aggregateType.Trim(),
            AggregateId = aggregateId.Trim(),
            Operation = operation.Trim(),
            PayloadJson = JsonSerializer.Serialize(payload, JsonOptions)
        }, cancellationToken);
    }
    public Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default) =>
        database.UpdateOutboxAsync(message, cancellationToken);
}