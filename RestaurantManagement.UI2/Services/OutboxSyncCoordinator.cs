namespace RestaurantManagement.UI2.Services;

/// <summary>Triggers durable outbox delivery at startup and whenever internet returns.</summary>
public sealed class OutboxSyncCoordinator : IDisposable
{
    private readonly INetworkStatusService _network;
    private readonly IOutboxSyncService _sync;

    public OutboxSyncCoordinator(INetworkStatusService network, IOutboxSyncService sync)
    {
        _network = network;
        _sync = sync;
        _network.NetworkStatusChanged += OnNetworkStatusChanged;
        if (_network.IsOnline) _ = SyncSafelyAsync();
    }

    private void OnNetworkStatusChanged(object? sender, bool online)
    {
        if (online) _ = SyncSafelyAsync();
    }

    private async Task SyncSafelyAsync()
    {
        try { await _sync.SyncPendingAsync(); }
        catch { /* Durable records remain in the outbox for the next retry trigger. */ }
    }

    public void Dispose() => _network.NetworkStatusChanged -= OnNetworkStatusChanged;
}