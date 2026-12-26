namespace RestaurantManagement.UI2.Services;

public interface IOutboxSyncService
{
    Task SyncPendingAsync(CancellationToken cancellationToken = default);
}