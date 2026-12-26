using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class ThemeSettingsPage : ContentPage
{
    private readonly IAuthenticationService _authenticationService;

    public ThemeSettingsPage(IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;
        ThemePicker.SelectedIndex = Preferences.Default.Get("swapdigit_theme", "System") switch
        {
            "Light" => 1,
            "Dark" => 2,
            _ => 0
        };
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
