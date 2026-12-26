using Microsoft.Extensions.DependencyInjection;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    // Resolving the coordinator here activates startup and reconnect sync.
    public AppShell(IServiceProvider services, OutboxSyncCoordinator syncCoordinator)
    {
        InitializeComponent();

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