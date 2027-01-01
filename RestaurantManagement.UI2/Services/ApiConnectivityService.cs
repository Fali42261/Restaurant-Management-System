using RestaurantManagement.UI2.Core;

namespace RestaurantManagement.UI2.Services;

/// <summary>Tracks reachability of the configured API, not just the device's network link.</summary>
public sealed class ApiConnectivityService : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly INetworkStatusService _networkStatus;
    private readonly CancellationTokenSource _stop = new();
    private int _isOnline;

    public ApiConnectivityService(HttpClient httpClient, INetworkStatusService networkStatus)
    {
        _httpClient = httpClient;
        _networkStatus = networkStatus;
        _networkStatus.NetworkStatusChanged += OnNetworkChanged;
        SetOnline(false);
        _ = ProbeLoopAsync();
    }

    public bool IsOnline => Volatile.Read(ref _isOnline) == 1;
    public event EventHandler<bool>? StatusChanged;

    private void OnNetworkChanged(object? sender, bool hasInternet)
    {
        if (!hasInternet) SetOnline(false);
        else _ = ProbeAsync(_stop.Token);
    }

    private async Task ProbeLoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            await ProbeAsync(_stop.Token);
            try { await Task.Delay(TimeSpan.FromSeconds(45), _stop.Token); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProbeAsync(CancellationToken cancellationToken)
    {
        if (!_networkStatus.IsOnline)
        {
            SetOnline(false);
            return;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            using var response = await _httpClient.GetAsync("health", HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            SetOnline(response.IsSuccessStatusCode);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { SetOnline(false); }
        catch (HttpRequestException) { SetOnline(false); }
        catch (TaskCanceledException) { SetOnline(false); }
    }

    private void SetOnline(bool online)
    {
        var value = online ? 1 : 0;
        if (Interlocked.Exchange(ref _isOnline, value) == value) return;
        MainThread.BeginInvokeOnMainThread(() => StatusChanged?.Invoke(this, online));
    }

    public void Dispose()
    {
        _networkStatus.NetworkStatusChanged -= OnNetworkChanged;
        _stop.Cancel();
        _stop.Dispose();
    }
}
