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

    private void OnToggleCurrentPassword(object sender, EventArgs e) =>
        TogglePassword(CurrentPasswordEntry, CurrentPasswordVisibilityButton);

    private void OnToggleNewPassword(object sender, EventArgs e) =>
        TogglePassword(NewPasswordEntry, NewPasswordVisibilityButton);

    private void OnToggleConfirmPassword(object sender, EventArgs e) =>
        TogglePassword(ConfirmPasswordEntry, ConfirmPasswordVisibilityButton);

    private async void OnChangePasswordClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(IdentifierEntry.Text) ||
            string.IsNullOrWhiteSpace(CurrentPasswordEntry.Text) ||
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
            ShowMessage("New password and confirmation do not match.");
            return;
        }

        ChangePasswordButton.IsEnabled = false;
        ChangePasswordButton.Text = "Updating...";
        try
        {
            await _authenticationService.ChangePasswordAsync(
                IdentifierEntry.Text.Trim(), CurrentPasswordEntry.Text, password, ConfirmPasswordEntry.Text);
            await DisplayAlert("Password updated", "Your password has been changed. Please sign in again with your new password.", "OK");
            await ((AppShell)Shell.Current).ShowLoginAsync();
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message);
        }
        finally
        {
            ChangePasswordButton.IsEnabled = true;
            ChangePasswordButton.Text = "Update password";
        }
    }

    private void ShowMessage(string message)
    {
        MessageLabel.Text = message;
        MessageLabel.IsVisible = true;
    }
}