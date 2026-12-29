using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class ChangePasswordPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;
    private string? _resetToken;

    public ChangePasswordPage(IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
    }

    private void TogglePassword(Entry entry, ImageButton button)
    {
        entry.IsPassword = !entry.IsPassword;
        button.Source = entry.IsPassword ? "eye.png" : "eye_off.png";
    }

    private void OnToggleNewPassword(object sender, EventArgs e) =>
        TogglePassword(NewPasswordEntry, NewPasswordVisibilityButton);

    private void OnToggleConfirmPassword(object sender, EventArgs e) =>
        TogglePassword(ConfirmPasswordEntry, ConfirmPasswordVisibilityButton);

    private async void OnSendOtpClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(EmailEntry.Text))
        {
            ShowMessage("Enter your registered email address.");
            return;
        }

        SendOtpButton.IsEnabled = false;
        SendOtpButton.Text = "Sending...";
        try
        {
            await _authenticationService.RequestPasswordResetOtpAsync(EmailEntry.Text.Trim());
            OtpEntry.IsVisible = true;
            VerifyOtpButton.IsVisible = true;
            ShowMessage("If an active account exists for this email, a verification code has been sent.");
        }
        catch (Exception ex) { ShowMessage(ex.Message); }
        finally
        {
            SendOtpButton.IsEnabled = true;
            SendOtpButton.Text = "Resend OTP";
        }
    }

    private async void OnVerifyOtpClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(EmailEntry.Text) || string.IsNullOrWhiteSpace(OtpEntry.Text))
        {
            ShowMessage("Enter your email address and the 6-digit OTP.");
            return;
        }

        VerifyOtpButton.IsEnabled = false;
        VerifyOtpButton.Text = "Verifying...";
        try
        {
            _resetToken = await _authenticationService.VerifyPasswordResetOtpAsync(EmailEntry.Text.Trim(), OtpEntry.Text.Trim());
            NewPasswordFields.IsVisible = true;
            OtpEntry.IsEnabled = false;
            VerifyOtpButton.IsVisible = false;
            SendOtpButton.IsVisible = false;
            EmailEntry.IsEnabled = false;
            ShowMessage("Email verified. You can now set a new password.");
        }
        catch (Exception ex) { ShowMessage(ex.Message); }
        finally
        {
            VerifyOtpButton.IsEnabled = true;
            VerifyOtpButton.Text = "Verify OTP";
        }
    }

    private async void OnResetPasswordClicked(object sender, EventArgs e)
    {
        MessageLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(_resetToken))
        {
            ShowMessage("Verify the email OTP before resetting your password.");
            return;
        }
        if (string.IsNullOrWhiteSpace(NewPasswordEntry.Text) ||
            string.IsNullOrWhiteSpace(ConfirmPasswordEntry.Text))
        {
            ShowMessage("Enter and confirm your new password.");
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
                EmailEntry.Text!.Trim(), _resetToken, password, ConfirmPasswordEntry.Text);
            await DisplayAlertAsync("Password reset", "Your password has been reset. Please sign in with your new password.", "OK");
            await ((AppShell)Shell.Current).ShowLoginAsync();
        }
        catch (Exception ex) { ShowMessage(ex.Message); }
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
