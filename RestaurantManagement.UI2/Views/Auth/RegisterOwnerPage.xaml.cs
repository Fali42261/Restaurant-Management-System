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

    private void TogglePassword(Entry entry, ImageButton button)
    {
        entry.IsPassword = !entry.IsPassword;
        button.Source = entry.IsPassword ? "eye_off.png" : "eye.png";
    }

    private void OnTogglePasswordVisibility(object sender, EventArgs e) =>
        TogglePassword(PasswordEntry, PasswordVisibilityButton);

    private void OnToggleConfirmPasswordVisibility(object sender, EventArgs e) =>
        TogglePassword(ConfirmPasswordEntry, ConfirmPasswordVisibilityButton);

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(NameEntry.Text) || string.IsNullOrWhiteSpace(EmailEntry.Text) ||
            string.IsNullOrWhiteSpace(MobileEntry.Text) || string.IsNullOrWhiteSpace(PasswordEntry.Text) ||
            string.IsNullOrWhiteSpace(ConfirmPasswordEntry.Text))
        {
            ShowMessage("Please fill in all fields.");
            return;
        }
        if (!string.Equals(PasswordEntry.Text, ConfirmPasswordEntry.Text, StringComparison.Ordinal))
        {
            ShowMessage("Password and confirm password do not match.");
            return;
        }
        var password = PasswordEntry.Text;
        if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) || !password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            ShowMessage("Password must be at least 8 characters and include uppercase, lowercase, number and special character.");
            return;
        }
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(EmailEntry.Text.Trim()))
        {
            ShowMessage("Enter a valid email address.");
            return;
        }
        var mobileDigits = new string(MobileEntry.Text.Where(char.IsDigit).ToArray());
        if (mobileDigits.Length is < 10 or > 15)
        {
            ShowMessage("Enter a valid mobile number with 10 to 15 digits.");
            return;
        }

        RegisterButton.IsEnabled = false;
        RegisterButton.Text = "Creating account...";
        try
        {
            var ok = await _authenticationService.RegisterOwnerAsync(new RegisterOwnerInput(
                NameEntry.Text.Trim(), EmailEntry.Text.Trim(), MobileEntry.Text.Trim(), password));
            if (!ok)
            {
                ShowMessage("Registration failed. This email or mobile may already be registered, or the server rejected the details.");
                return;
            }
            // Registration returns an authenticated response, but the user must sign in explicitly.
            // Clear the registration-created session so the app cannot open the dashboard automatically.
            await _authenticationService.LogoutAsync();
            await DisplayAlertAsync("Account created", "Your account has been created successfully. Please sign in to continue.", "OK");
            await ((AppShell)Shell.Current).ShowLoginAsync();
        }
        catch (HttpRequestException)
        {
            ShowMessage("Cannot reach the API. Registration requires an internet connection. No account was created on this device.");
        }
        catch (InvalidOperationException ex)
        {
            ShowMessage(ex.Message);
        }
        catch (Exception ex)
        {
            ShowMessage($"Registration failed: {ex.Message}");
        }
        finally
        {
            RegisterButton.IsEnabled = true;
            RegisterButton.Text = "Create account";
        }
    }

    private void ShowMessage(string message)
    {
        MessageLabel.Text = message;
        MessageLabel.IsVisible = true;
    }
}