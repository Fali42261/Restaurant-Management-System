using RestaurantManagement.UI2.Services;
using Microsoft.Extensions.DependencyInjection;

namespace RestaurantManagement.UI2;

public partial class LoginPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IOutboxSyncService _outboxSyncService;
    private readonly IServiceProvider _services;

    public LoginPage(IAuthenticationService authenticationService, IOutboxSyncService outboxSyncService, IServiceProvider services)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
        _outboxSyncService = outboxSyncService;
        _services = services;
        OfflineButton.IsVisible = Connectivity.Current.NetworkAccess != NetworkAccess.Internet;
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(() => OfflineButton.IsVisible = e.NetworkAccess != NetworkAccess.Internet);

    protected override void OnDisappearing()
    {
        Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
        base.OnDisappearing();
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(_services.GetRequiredService<RegisterOwnerPage>());
    }

    private async void OnContinueOfflineClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        OfflineButton.IsEnabled = false;
        try
        {
            if (!await _authenticationService.ContinueOfflineAsync())
            {
                ErrorLabel.Text = "No valid previous sign-in was found on this device, or the 7-day offline access window has expired. Connect to the internet and sign in.";
                ErrorLabel.IsVisible = true;
                return;
            }

            await ((AppShell)Shell.Current).ShowWorkspaceAsync();
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Offline access could not start: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
        finally { OfflineButton.IsEnabled = true; }
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(EmailEntry.Text) || string.IsNullOrWhiteSpace(PasswordEntry.Text))
        {
            ErrorLabel.Text = "Enter both email/mobile and password.";
            ErrorLabel.IsVisible = true;
            return;
        }

        SignInButton.IsEnabled = false;
        SignInButton.Text = "Signing in...";
        try
        {
            var success = await _authenticationService.LoginAsync(EmailEntry.Text.Trim(), PasswordEntry.Text);
            if (!success)
            {
                ErrorLabel.Text = "Sign-in failed. Check your credentials or confirm your account details.";
                ErrorLabel.IsVisible = true;
                return;
            }

            await _outboxSyncService.SyncPendingAsync();
            await ((AppShell)Shell.Current).ShowWorkspaceAsync();
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = ex.Message;
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            SignInButton.IsEnabled = true;
            SignInButton.Text = "Sign in";
        }
    }
}
