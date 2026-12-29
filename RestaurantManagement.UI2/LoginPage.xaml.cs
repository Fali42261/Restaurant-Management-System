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
    }


    protected override void OnDisappearing()
    {
        base.OnDisappearing();

        // Clear the password whenever the user leaves the Login page.
        PasswordEntry.Text = string.Empty;
        PasswordEntry.IsPassword = true;
        PasswordVisibilityButton.Source = "eye_off.png";
        ErrorLabel.Text = string.Empty;
        ErrorLabel.IsVisible = false;
    }

    private async void OnRegisterClicked(object sender, EventArgs e) =>
        await Navigation.PushAsync(_services.GetRequiredService<RegisterOwnerPage>());

    private void OnTogglePasswordVisibility(object sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        PasswordVisibilityButton.Source = PasswordEntry.IsPassword ? "eye_off.png" : "eye.png";
    }

    private async void OnChangePasswordClicked(object sender, EventArgs e) =>
        await Navigation.PushAsync(_services.GetRequiredService<ChangePasswordPage>());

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