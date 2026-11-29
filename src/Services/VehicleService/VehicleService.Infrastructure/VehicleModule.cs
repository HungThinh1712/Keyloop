using IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VehicleService.Application;
using VehicleService.Domain;

namespace VehicleService.Infrastructure;

public static class VehicleModule
{
    public static IServiceCollection AddVehicleModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=vehicledb;Username=keyloop;Password=keyloop";
        services.AddDbContext<VehicleDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IVehicleReader, VehicleStore>();
        services.AddScoped<IVehicleWriter, VehicleStore>();
        return services;
    }
}
