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

        SetThemeColor("AppBackground", isDark ? "#101923" : "#F5F7FA");
        SetThemeColor("Surface", isDark ? "#1B2733" : "#FFFFFF");
        SetThemeColor("SurfaceSubtle", isDark ? "#24313D" : "#F1F4F6");
        SetThemeColor("SidebarBackground", isDark ? "#16222D" : "#FFFFFF");
        SetThemeColor("HeaderBackground", isDark ? "#16222D" : "#FFFFFF");
        SetThemeColor("Primary", isDark ? "#24A6B2" : "#087E8B");
        SetThemeColor("PrimaryDark", isDark ? "#9BE3E7" : "#075B66");
        SetThemeColor("PrimarySoft", isDark ? "#203B42" : "#EAF4F5");
        SetThemeColor("PrimarySoftBorder", isDark ? "#29454B" : "#E1EFF0");
        SetThemeColor("TextPrimary", isDark ? "#F1F5F9" : "#17232D");
        SetThemeColor("TextSecondary", isDark ? "#C2CDD6" : "#465661");
        SetThemeColor("TextMuted", isDark ? "#A6B3BF" : "#667481");
        SetThemeColor("Border", isDark ? "#344351" : "#E1E8ED");
        SetThemeColor("InputBackground", isDark ? "#1B2733" : "#FFFFFF");
        SetThemeColor("Danger", isDark ? "#F08B8B" : "#B93838");
        SetThemeColor("Success", isDark ? "#56C895" : "#16865B");
        SetThemeColor("Warning", isDark ? "#E6AD58" : "#C47A16");
    }

    private void SetThemeColor(string key, string value) => Resources[key] = Color.FromArgb(value);

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        ApplyThemeResources();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        WriteStartup("App.CreateWindow", "Creating a Shell window.");
        var window = new Window(_appShell) { Title = "Food" };
        window.Created += (_, _) =>
            _appShell.Dispatcher.Dispatch(async () =>
            {
                WriteStartup("App.WindowCreated", "Restoring session through the normal startup flow.");
                try
                {
                    await _appShell.InitializeStartupAsync();
                    WriteStartup("App.StartupComplete", "Startup initialization returned.");
                }
                catch (Exception exception)
                {
                    WriteStartup("App.StartupInitialization", exception);
                    throw;
                }
            });
        return window;
    }

    private static void WriteStartup(string stage, Exception exception)
    {
#if WINDOWS
        RestaurantManagement.UI2.WinUI.StartupDiagnostics.Write(stage, exception);
#endif
    }

    private static void WriteStartup(string stage, string detail)
    {
#if WINDOWS
        RestaurantManagement.UI2.WinUI.StartupDiagnostics.Write(stage, detail);
#endif
    }
}
