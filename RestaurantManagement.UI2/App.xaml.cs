namespace RestaurantManagement.UI2;

public partial class App : Application
{
    private readonly AppShell _appShell;

    public App(AppShell appShell)
    {
        InitializeComponent();
        _appShell = appShell;

        UserAppTheme = Preferences.Default.Get("swapdigit_theme", "System") switch
        {
            "Light" => AppTheme.Light,
            "Dark" => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };

        ApplyThemeResources();
        RequestedThemeChanged += OnRequestedThemeChanged;
    }

    public void ApplyThemeResources()
    {
        var isDark = RequestedTheme == AppTheme.Dark;

        Resources["AppBackground"] = Color.FromArgb(isDark ? "#101923" : "#F5F7FA");
        Resources["Surface"] = Color.FromArgb(isDark ? "#1B2733" : "#FFFFFF");
        Resources["Primary"] = Color.FromArgb(isDark ? "#24A6B2" : "#087E8B");
        Resources["PrimaryDark"] = Color.FromArgb(isDark ? "#9BE3E7" : "#075B66");
        Resources["TextPrimary"] = Color.FromArgb(isDark ? "#F1F5F9" : "#17232D");
        Resources["TextMuted"] = Color.FromArgb(isDark ? "#A6B3BF" : "#667481");
        Resources["Border"] = Color.FromArgb(isDark ? "#344351" : "#E1E8ED");
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        ApplyThemeResources();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Restore the persisted owner session after the native window is created.
        var window = new Window(_appShell);
        window.Created += (_, _) =>
            _appShell.Dispatcher.Dispatch(async () =>
            {
                // Select and render Login only after the native window has attached
                // the Shell handler. Then restore a valid session in the background.
                _appShell.ShowLoginImmediately();
                await _appShell.InitializeStartupAsync();
            });
        return window;
    }
}
