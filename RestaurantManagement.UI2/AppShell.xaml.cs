using Microsoft.Extensions.DependencyInjection;

namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    public AppShell(IServiceProvider services)
    {
        InitializeComponent();

        // Resolve pages through MAUI DI so constructor-injected services and
        // view models are supplied when Shell creates each page.
        LoginShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<LoginPage>());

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
