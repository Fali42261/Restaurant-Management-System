namespace RestaurantManagement.UI2.Services;
public sealed class NetworkStatusService : INetworkStatusService, IDisposable
{
    public NetworkStatusService() => Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    public bool IsOnline => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
    public event EventHandler<bool>? NetworkStatusChanged;
    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e) =>
        NetworkStatusChanged?.Invoke(this, e.NetworkAccess == NetworkAccess.Internet);
    public void Dispose() => Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
}