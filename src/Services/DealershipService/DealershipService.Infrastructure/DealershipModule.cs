using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using DealershipService.Application;
using DealershipService.Domain;
using IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DealershipService.Infrastructure;

public static class DealershipModule
{
    public static IServiceCollection AddDealershipModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=dealershipdb;Username=keyloop;Password=keyloop";
        services.AddDbContext<DealershipDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton<RedisConnector>();
        services.AddSingleton<CacheAside>();
        services.AddScoped<DealershipReader>();
        services.AddScoped<IDealershipReader>(provider => provider.GetRequiredService<DealershipReader>());
        services.AddScoped<IDealershipCache>(provider => provider.GetRequiredService<DealershipReader>());
        return services;
    }
}
