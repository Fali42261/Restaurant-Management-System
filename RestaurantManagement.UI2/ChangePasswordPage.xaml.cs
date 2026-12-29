using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class ChangePasswordPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;

    public ChangePasswordPage(IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
    }

    private void TogglePassword(Entry entry, ImageButton button)
    {
        entry.IsPassword = !entry.IsPassword;
        button.Source = entry.IsPassword ? "eye.png" : "eye-off.png";
    }

    private void OnToggleNewPassword(object sender, EventArgs e) =>
        TogglePassword(NewPasswordEntry, NewPasswordVisibilityButton);

    private void OnToggleConfirmPassword(object sender, EventArgs e) =>
        TogglePassword(ConfirmPasswordEntry, ConfirmPasswordVisibilityButton);

    private async void OnResetPasswordClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(EmailEntry.Text) ||
            string.IsNullOrWhiteSpace(NewPasswordEntry.Text) ||
            string.IsNullOrWhiteSpace(ConfirmPasswordEntry.Text))
        {
            ShowMessage("Please complete all fields.");
            return;
        }

        var password = NewPasswordEntry.Text;
        if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) || !password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            ShowMessage("New password must be at least 8 characters and include uppercase, lowercase, number and special character.");
            return;
        }

        if (!string.Equals(password, ConfirmPasswordEntry.Text, StringComparison.Ordinal))
        {
            ShowMessage("Password and confirmation do not match.");
            return;
        }

        ResetPasswordButton.IsEnabled = false;
        ResetPasswordButton.Text = "Resetting...";
        try
        {
            await _authenticationService.ResetPasswordAsync(
                EmailEntry.Text.Trim(), password, ConfirmPasswordEntry.Text);
            await DisplayAlert("Password reset", "If the account exists, its password has been reset. Please sign in with the new password.", "OK");
            await ((AppShell)Shell.Current).ShowLoginAsync();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message);
        }
        finally
        {
            ResetPasswordButton.IsEnabled = true;
            ResetPasswordButton.Text = "Reset Password";
        }
    }

    private void ShowMessage(string message)
    {
        MessageLabel.Text = message;
        MessageLabel.IsVisible = true;
    }
}