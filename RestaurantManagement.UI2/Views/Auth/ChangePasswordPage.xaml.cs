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
        button.Source = entry.IsPassword ? "eye_off.png" : "eye.png";
    }

    private void OnToggleNewPassword(object sender, EventArgs e) =>
        TogglePassword(NewPasswordEntry, NewPasswordVisibilityButton);

    private void OnToggleConfirmPassword(object sender, EventArgs e) =>
        TogglePassword(ConfirmPasswordEntry, ConfirmPasswordVisibilityButton);

    private async void OnResetPasswordClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = NewPasswordEntry.Text ?? string.Empty;
        var confirmPassword = ConfirmPasswordEntry.Text ?? string.Empty;

        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
        {
            ShowMessage("Enter a valid registered email address.");
            return;
        }
        if (password.Length < 8 || !password.Any(char.IsUpper) || !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) || !password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            ShowMessage("Password must be at least 8 characters and include uppercase, lowercase, number and special character.");
            return;
        }
        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            ShowMessage("Password and confirm password do not match.");
            return;
        }

        ResetPasswordButton.IsEnabled = false;
        ResetPasswordButton.Text = "Resetting...";
        try
        {
            await _authenticationService.ResetPasswordAsync(email, password, confirmPassword);
            await DisplayAlertAsync("Password reset", "Password reset successfully. Please sign in with your new password.", "OK");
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
