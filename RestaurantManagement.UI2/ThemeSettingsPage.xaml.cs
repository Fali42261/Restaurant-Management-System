namespace RestaurantManagement.UI2;

public partial class ThemeSettingsPage : ContentPage
{

    public ThemeSettingsPage()
    {
        InitializeComponent();
        _ = LoadOwnerDetailsAsync();
        ThemePicker.SelectedIndex = Preferences.Default.Get("swapdigit_theme", "System") switch
        {
            "Light" => 1,
            "Dark" => 2,
            _ => 0
        };
    }


    private async Task LoadOwnerDetailsAsync()
    {
        try
        {
            var profile = await _authenticationService.GetProfileAsync();
            if (profile is null) return;
            OwnerEmailLabel.Text = profile.Email;
            OwnerMobileLabel.Text = profile.MobileNumber;
        }
        catch { }
    }

    private async void OnChangePasswordClicked(object sender, EventArgs e)
    {
        PasswordStatus.IsVisible = false;
        if (string.IsNullOrWhiteSpace(PasswordIdentifierEntry.Text) ||
            string.IsNullOrWhiteSpace(CurrentPasswordEntry.Text) ||
            string.IsNullOrWhiteSpace(NewPasswordEntry.Text) ||
            string.IsNullOrWhiteSpace(ConfirmPasswordEntry.Text))
        {
            PasswordStatus.Text = "Complete all password fields.";
            PasswordStatus.IsVisible = true;
            return;
        }
        try
        {
            await _authenticationService.ChangePasswordAsync(PasswordIdentifierEntry.Text.Trim(),
                CurrentPasswordEntry.Text, NewPasswordEntry.Text, ConfirmPasswordEntry.Text);
            CurrentPasswordEntry.Text = NewPasswordEntry.Text = ConfirmPasswordEntry.Text = string.Empty;
            PasswordStatus.Text = "Password updated successfully.";
        }
        catch (Exception ex) { PasswordStatus.Text = ex.Message; }
        PasswordStatus.IsVisible = true;
    }

    private void OnThemeChanged(object sender, EventArgs e)
    {
        var theme = ThemePicker.SelectedIndex switch
        {
            1 => "Light",
            2 => "Dark",
            _ => "System"
        };
        Preferences.Default.Set("swapdigit_theme", theme);
        Application.Current!.UserAppTheme = theme switch
        {
            "Light" => AppTheme.Light,
            "Dark" => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    private async void OnSignOutClicked(object sender, EventArgs e)
    {
        await _authenticationService.LogoutAsync();
        await ((AppShell)Shell.Current).ShowLoginAsync();
    }
}