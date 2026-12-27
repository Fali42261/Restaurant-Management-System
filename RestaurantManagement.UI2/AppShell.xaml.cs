using Microsoft.Extensions.DependencyInjection;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    private readonly IAuthenticationService _authenticationService;
    private bool _startupInitialized;

    // Resolving the coordinator here activates startup and reconnect sync.
    public AppShell(IServiceProvider services, OutboxSyncCoordinator syncCoordinator,
        IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;

        LoginShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<LoginPage>());
        KitchenShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<KitchenPage>());
        PosShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<PosPage>());
        DashboardShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<MainPage>());
        SettingsShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<ThemeSettingsPage>());
    }

    public async Task InitializeStartupAsync()
    {
        if (_startupInitialized) return;
        _startupInitialized = true;

        try
        {
            if (await _authenticationService.RestoreSessionAsync())
                await ShowWorkspaceAsync();
            else
                await ShowLoginAsync();
        }
        catch
        {
            // A startup restore failure must not silently sign the user out or crash the app.
            // Keep the sign-in route available; the saved session remains untouched.
            await ShowLoginAsync();
        }
    }

    public async Task ShowWorkspaceAsync()
    {
        FlyoutBehavior = Microsoft.Maui.FlyoutBehavior.Flyout;
        await GoToAsync("//dashboard");
    }

    public async Task ShowLoginAsync()
    {
        FlyoutBehavior = Microsoft.Maui.FlyoutBehavior.Disabled;
        await GoToAsync("//login");
    }
}
