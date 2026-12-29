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
        _authenticationService = authenticationService;\n        Routing.RegisterRoute("register-owner", typeof(RegisterOwnerPage));\n        Routing.RegisterRoute("change-password", typeof(ChangePasswordPage));

        // Use the same ShellContent DataTemplate lifecycle as every other page.
        // Assigning Login directly to Content during Shell construction can leave
        // the Windows Shell host without a realized root page on first launch.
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

        // Render Login immediately; startup session validation may take time.
        CurrentItem = LoginFlyoutItem;
    }

    /// <summary>
    /// Selects the sign-in page after the native window is attached to the Shell.
    /// Setting CurrentItem only in the Shell constructor can happen before the
    /// Windows handler is ready, leaving the native window with an empty surface.
    /// </summary>
    public void ShowLoginImmediately()
    {
        FlyoutBehavior = Microsoft.Maui.FlyoutBehavior.Disabled;
        CurrentItem = LoginFlyoutItem;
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

    public Task ShowWorkspaceAsync()
    {
        FlyoutBehavior = Microsoft.Maui.FlyoutBehavior.Flyout;
        CurrentItem = DashboardFlyoutItem;
        return Task.CompletedTask;
    }

    public Task ShowLoginAsync()
    {
        ShowLoginImmediately();
        return Task.CompletedTask;
    }
}
