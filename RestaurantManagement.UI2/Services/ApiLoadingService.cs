using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RestaurantManagement.UI2.Services;

public sealed class ApiLoadingService : INotifyPropertyChanged
{
    private int _activeRequests;
    private bool _isLoading;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsLoading => _isLoading;

    public void RequestStarted() => UpdateRequestCount(1);

    public void RequestFinished() => UpdateRequestCount(-1);

    private void UpdateRequestCount(int delta)
    {
        var active = delta > 0
            ? Interlocked.Increment(ref _activeRequests)
            : Math.Max(0, Interlocked.Decrement(ref _activeRequests));

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var loading = active > 0;
            if (_isLoading == loading) return;
            _isLoading = loading;
            OnPropertyChanged(nameof(IsLoading));
        });
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class ApiLoadingHandler(ApiLoadingService loadingService) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        loadingService.RequestStarted();
        try
        {
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            loadingService.RequestFinished();
        }
    }
}
