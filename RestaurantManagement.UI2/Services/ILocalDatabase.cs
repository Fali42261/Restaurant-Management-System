using RestaurantManagement.UI2.Models;
namespace RestaurantManagement.UI2.Services;
public interface ILocalDatabase
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<int> InsertOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingOutboxAsync(string ownerId, int take = 100, CancellationToken cancellationToken = default);
    Task UpdateOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task SaveOrderAggregateAsync(PosOrder order, IReadOnlyList<PosOrderItem> items, PosBill bill, PosPayment? payment, PosKotTicket kot, OutboxMessage outbox, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PosOrder>> GetOrdersAsync(string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PosOrderItem>> GetOrderItemsAsync(string orderId, CancellationToken cancellationToken = default);
    Task ApplyRemoteOrderAsync(PosOrder order, IReadOnlyList<PosOrderItem> items, PosBill bill, PosPayment? payment, PosKotTicket kot, string ownerId, CancellationToken cancellationToken = default);
    Task MarkOrderSyncedAsync(string orderId, string ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PosKotTicket>> GetKotTicketsAsync(string ownerId, CancellationToken cancellationToken = default);
    Task SaveKotStatusAsync(PosKotTicket ticket, OutboxMessage outbox, CancellationToken cancellationToken = default);
    Task ApplyRemoteKotStatusAsync(string kotId, string status, DateTime updatedUtc, string ownerId, CancellationToken cancellationToken = default);
}
