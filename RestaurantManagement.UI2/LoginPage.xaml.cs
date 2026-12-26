using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class LoginPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;

    public LoginPage(IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;
        if (string.IsNullOrWhiteSpace(EmailEntry.Text) || string.IsNullOrWhiteSpace(PasswordEntry.Text))
        {
            ErrorLabel.Text = "Enter both email and password.";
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
                ErrorLabel.Text = "Sign-in failed. Check your credentials and API connection.";
                ErrorLabel.IsVisible = true;
                return;
            }

            await ((AppShell)Shell.Current).ShowWorkspaceAsync();
        }
        catch (HttpRequestException)
        {
            ErrorLabel.Text = "Cannot reach the API. Start the DEVAPI2 service and try again.";
            ErrorLabel.IsVisible = true;
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"Sign-in failed: {ex.Message}";
            ErrorLabel.IsVisible = true;
        }
        finally
        {
            SignInButton.IsEnabled = true;
            SignInButton.Text = "Sign in";
        }
    }
}
