using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class RegisterOwnerPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IOutboxSyncService _outboxSyncService;

    public RegisterOwnerPage(IAuthenticationService authenticationService, IOutboxSyncService outboxSyncService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
        _outboxSyncService = outboxSyncService;
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(NameEntry.Text) || string.IsNullOrWhiteSpace(EmailEntry.Text) ||
            string.IsNullOrWhiteSpace(MobileEntry.Text) || string.IsNullOrWhiteSpace(PasswordEntry.Text))
        {
            MessageLabel.Text = "Please fill in all fields.";
            MessageLabel.IsVisible = true;
            return;
        }

        RegisterButton.IsEnabled = false;
        RegisterButton.Text = "Creating account...";
        try
        {
            var ok = await _authenticationService.RegisterOwnerAsync(new RegisterOwnerInput(
                NameEntry.Text.Trim(), EmailEntry.Text.Trim(), MobileEntry.Text.Trim(), PasswordEntry.Text));
            if (!ok)
            {
                MessageLabel.Text = "Registration failed. Check the details or confirm whether this email/mobile is already registered.";
                MessageLabel.IsVisible = true;
                return;
            }
            await _outboxSyncService.SyncPendingAsync();
            await ((AppShell)Shell.Current).ShowWorkspaceAsync();
        }
        catch (HttpRequestException)
        {
            MessageLabel.Text = "Cannot reach the API. Start the DEVAPI2 service and try again.";
            MessageLabel.IsVisible = true;
        }
        catch (Exception ex)
        {
            MessageLabel.Text = $"Registration failed: {ex.Message}";
            MessageLabel.IsVisible = true;
        }
        finally
        {
            RegisterButton.IsEnabled = true;
            RegisterButton.Text = "Create account";
        }
    }
}
