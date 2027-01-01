using RestaurantManagement.UI2.Core;
using RestaurantManagement.UI2.Services;
using RestaurantManagement.UI2.ViewModels;
namespace RestaurantManagement.UI2;
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddSingleton<ApiLoadingService>();
        builder.Services.AddTransient<ApiLoadingHandler>();
        builder.Services.AddSingleton(sp =>
        {
            var loadingHandler = sp.GetRequiredService<ApiLoadingHandler>();
            loadingHandler.InnerHandler = new HttpClientHandler();
            return new HttpClient(loadingHandler)
            {
                BaseAddress = new Uri(ApiClientConfiguration.BaseUrls.Current),
                Timeout = TimeSpan.FromSeconds(30)
            };
        });
        builder.Services.AddSingleton<IAuthenticationService, AuthenticationService>();
        builder.Services.AddSingleton<IDashboardService, DashboardService>();
        builder.Services.AddSingleton<ISettingsService, SettingsService>();
        builder.Services.AddSingleton<WorkspaceNavigationService>();
        builder.Services.AddTransient<DashboardViewModel>(); builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<LoginViewModel>(); builder.Services.AddTransient<KitchenViewModel>();
        builder.Services.AddTransient<MainPage>(); builder.Services.AddTransient<PosPage>(); builder.Services.AddTransient<KitchenPage>();
        builder.Services.AddTransient<SettingsPage>(); builder.Services.AddTransient<LoginPage>(); builder.Services.AddTransient<StartupPage>();
        builder.Services.AddTransient<RegisterOwnerPage>(); builder.Services.AddTransient<ChangePasswordPage>();
        builder.Services.AddSingleton<WorkspacePage>(); builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<ILocalDatabase, LocalDatabase>(); builder.Services.AddSingleton<IPosOrderService, PosOrderService>();
        builder.Services.AddSingleton<IOfflineQueue, OfflineQueue>(); builder.Services.AddSingleton<INetworkStatusService, NetworkStatusService>();
        builder.Services.AddSingleton<ApiConnectivityService>();
        builder.Services.AddSingleton<IOutboxSyncService, OutboxSyncService>(); builder.Services.AddSingleton<OutboxSyncCoordinator>();
        return builder.Build();
    }
}
