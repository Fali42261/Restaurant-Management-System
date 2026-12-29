using Microsoft.Extensions.DependencyInjection;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    private readonly IAuthenticationService _authenticationService;
    private bool _startupInitialized;

    public AppShell(IServiceProvider services, OutboxSyncCoordinator syncCoordinator,
        IAuthenticationService authenticationService)
    {
        InitializeComponent();
        _authenticationService = authenticationService;

        Routing.RegisterRoute("register-owner", typeof(RegisterOwnerPage));
        Routing.RegisterRoute("change-password", typeof(ChangePasswordPage));

        LoginShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<LoginPage>());
        WorkspaceShellContent.ContentTemplate =
            new DataTemplate(() => services.GetRequiredService<WorkspacePage>());

        CurrentItem = LoginFlyoutItem;
    }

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
            await ShowLoginAsync();
        }
    }

    public Task ShowWorkspaceAsync()
    {
        FlyoutBehavior = Microsoft.Maui.FlyoutBehavior.Disabled;
        CurrentItem = WorkspaceFlyoutItem;
        return Task.CompletedTask;
    }

    public Task ShowLoginAsync()
    {
        ShowLoginImmediately();
        return Task.CompletedTask;
    }
}