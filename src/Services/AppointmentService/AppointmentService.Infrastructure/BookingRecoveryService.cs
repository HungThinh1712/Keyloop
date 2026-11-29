using System.Net.Http.Json;
using System.Text.Json;
using AppointmentService.Application;
using AppointmentService.Domain;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using IntegrationEvents;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;

namespace AppointmentService.Infrastructure;

public sealed class BookingRecoveryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<BookingRecoveryService> _logger;

    public BookingRecoveryService(IServiceScopeFactory scopeFactory, ILogger<BookingRecoveryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<IAppointmentRepository>();
                var mediator = scope.ServiceProvider.GetRequiredService<MediatR.IMediator>();
                foreach (var saga in await repository.IncompleteAsync(stoppingToken))
                {
                    await mediator.Send(new CreateAppointmentCommand(saga.CustomerId, saga.VehicleId, saga.DealershipId, saga.ServiceTypeId, saga.StartTimeUtc, saga.IdempotencyKey, saga.CallerRole, saga.CallerId), stoppingToken);
                }
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Booking recovery pass failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }
}

public static class AppointmentModule
{
    public static IServiceCollection AddAppointmentModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=appointmentdb;Username=keyloop;Password=keyloop";
        services.AddDbContext<AppointmentDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton<RedisConnector>();
        services.AddSingleton<CacheAside>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        services.AddScoped<IBookingPrecheck, CustomerExistsPrecheck>();
        services.AddScoped<IBookingPrecheck, VehicleOwnershipPrecheck>();
        services.AddScoped<IBookingPrecheck, ServiceConfigurationPrecheck>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<AppointmentBookingSaga>());
        services.AddValidatorsFromAssemblyContaining<CreateAppointmentCommandValidator>();
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient<AppointmentServiceTokenHandler>();
        services.AddHostedService<BookingRecoveryService>();
        AddClient<ICustomerGateway, CustomerGateway>(services, configuration, "Services:Customer");
        AddClient<IVehicleGateway, VehicleGateway>(services, configuration, "Services:Vehicle");
        AddClient<IDealershipGateway, DealershipGateway>(services, configuration, "Services:Dealership");
        AddClient<IResourceGateway, ResourceGateway>(services, configuration, "Services:Resource");
        return services;
    }

    private static void AddClient<TInterface, TClient>(IServiceCollection services, IConfiguration configuration, string key)
        where TInterface : class
        where TClient : class, TInterface
    {
        var address = configuration[key] ?? "http://localhost";
        services.AddHttpClient<TInterface, TClient>(client => client.BaseAddress = new Uri(address))
            .AddHttpMessageHandler<AppointmentServiceTokenHandler>()
            .AddStandardResilienceHandler();
    }
}
