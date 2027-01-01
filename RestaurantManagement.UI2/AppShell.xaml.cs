using Microsoft.Extensions.DependencyInjection;
using RestaurantManagement.UI2.Services;

namespace RestaurantManagement.UI2;

public partial class AppShell : Shell
{
    private readonly IAuthenticationService _authenticationService;
    private readonly ApiLoadingService _apiLoadingService;
    private bool _startupInitialized;

    public AppShell(IServiceProvider services, OutboxSyncCoordinator syncCoordinator,
        IAuthenticationService authenticationService, ApiLoadingService apiLoadingService)
    {
        WriteStartup("AppShell.Constructor", "Initializing Shell.");
        InitializeComponent();
        _authenticationService = authenticationService;
        _apiLoadingService = apiLoadingService;
        Navigated += OnShellNavigated;

        Routing.RegisterRoute("register-owner", typeof(RegisterOwnerPage));
        Routing.RegisterRoute("change-password", typeof(ChangePasswordPage));

        LoginShellContent.ContentTemplate = new DataTemplate(() =>
        {
            WriteStartup("AppShell.LoginTemplate", "Creating LoginPage.");
            try { return services.GetRequiredService<LoginPage>(); }
            catch (Exception exception)
            {
                WriteStartup("AppShell.LoginTemplate", exception);
                throw;
            }
        });
        WorkspaceShellContent.ContentTemplate = new DataTemplate(() =>
        {
            WriteStartup("AppShell.WorkspaceTemplate", "Creating WorkspacePage.");
            try { return services.GetRequiredService<WorkspacePage>(); }
            catch (Exception exception)
            {
                WriteStartup("AppShell.WorkspaceTemplate", exception);
                throw;
            }
        });

        CurrentItem = LoginFlyoutItem;
        WriteStartup("AppShell.Constructor", "Login selected.");
    }

    private void OnShellNavigated(object? sender, ShellNavigatedEventArgs e)
    {
        if (CurrentPage is not ContentPage page || page.Content is Grid grid && grid.Children.OfType<ApiLoadingOverlay>().Any())
            return;

        var content = page.Content;
        if (content is null) return;
        page.Content = null;
        var root = new Grid();
        root.Children.Add(content);
        root.Children.Add(new ApiLoadingOverlay(_apiLoadingService));
        page.Content = root;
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
            {
                WriteStartup("AppShell.SessionRestore", "A valid session was restored; selecting Workspace.");
                await ShowWorkspaceAsync();
            }
            else
            {
                WriteStartup("AppShell.SessionRestore", "No valid session; selecting Login.");
                await ShowLoginAsync();
            }
        }
        catch (Exception exception)
        {
            WriteStartup("AppShell.InitializeStartup", exception);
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
