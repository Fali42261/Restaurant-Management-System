using Microsoft.Extensions.DependencyInjection;
using SwapDigit.Application.Sync;

namespace SwapDigit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISyncService, SyncService>();
        return services;
    }
}
