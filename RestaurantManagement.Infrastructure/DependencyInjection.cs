using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SwapDigit.Application.Abstractions.Persistence;
using SwapDigit.Infrastructure.Persistence;
using SwapDigit.Infrastructure.Repositories;

namespace SwapDigit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IUnitOfWork, SqlUnitOfWork>();
        services.AddScoped<ISyncRepository, SqlSyncRepository>();
        services.AddScoped<IOwnerAccountRepository, SqlOwnerAccountRepository>();
        return services;
    }
}
