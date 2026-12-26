using RestaurantManagement.UI2.Models;
namespace RestaurantManagement.UI2.Services;
public interface IOfflineQueue
{
    Task QueueAsync(string aggregateType, string aggregateId, string operation, object payload, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(string ownerId, int take = 100, CancellationToken cancellationToken = default);
    Task UpdateAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}