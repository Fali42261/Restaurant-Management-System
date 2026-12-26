using RestaurantManagement.UI2.Models;
namespace RestaurantManagement.UI2.Services;
public interface ILocalDatabase
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<int> InsertOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingOutboxAsync(int take = 100, CancellationToken cancellationToken = default);
    Task UpdateOutboxAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}