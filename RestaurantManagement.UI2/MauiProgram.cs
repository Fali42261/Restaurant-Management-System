using Microsoft.Extensions.Logging;
using RestaurantManagement.UI2.Services;
using RestaurantManagement.UI2.ViewModels;

namespace RestaurantManagement.UI2;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddSingleton<IDashboardService, DashboardService>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddSingleton<AppShell>();

        // Local-first persistence and connectivity abstractions.
        builder.Services.AddSingleton<ILocalDatabase, LocalDatabase>();
        builder.Services.AddSingleton<IOfflineQueue, OfflineQueue>();
        builder.Services.AddSingleton<INetworkStatusService, NetworkStatusService>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}