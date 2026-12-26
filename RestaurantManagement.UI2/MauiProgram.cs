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

        // Dependency injection keeps Views, ViewModels and data services separate.
        builder.Services.AddSingleton<IDashboardService, DashboardService>();
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<MainPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        return builder.Build();
    }
}