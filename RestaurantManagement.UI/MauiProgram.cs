using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using RestaurantManagement.UI.Services;

namespace RestaurantManagement.UI
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

builder.Logging.SetMinimumLevel(LogLevel.Information);
            builder.Logging.AddProvider(new RollingFileLoggerProvider(Path.Combine(FileSystem.AppDataDirectory, "Logs")));

#if DEBUG
            builder.Logging.AddDebug();
#endif

            var app = builder.Build();
            UiLog.Configure(app.Services.GetRequiredService<ILoggerFactory>());
            return app;
        }
    }
}
