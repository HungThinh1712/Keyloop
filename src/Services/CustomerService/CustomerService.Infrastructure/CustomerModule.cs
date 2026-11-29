using CustomerService.Application;
using CustomerService.Domain;
using IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerService.Infrastructure;

public static class CustomerModule
{
    public static IServiceCollection AddCustomerModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=customerdb;Username=keyloop;Password=keyloop";
        services.AddDbContext<CustomerDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ICustomerReader, CustomerStore>();
        services.AddScoped<ICustomerWriter, CustomerStore>();
        return services;
    }

    public static async Task InitializeAsync(this CustomerDbContext db, CancellationToken cancellationToken)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }
}
