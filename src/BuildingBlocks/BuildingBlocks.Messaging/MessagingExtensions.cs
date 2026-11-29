using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddKeyloopMessaging<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? configureConsumers = null)
        where TDbContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        var host = configuration["RabbitMq:Host"] ?? "localhost";
        var username = configuration["RabbitMq:Username"] ?? "guest";
        var password = configuration["RabbitMq:Password"] ?? "guest";

        services.AddMassTransit(bus =>
        {
            configureConsumers?.Invoke(bus);
            bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
            {
                outbox.UsePostgres();
                outbox.UseBusOutbox();
            });
            bus.UsingRabbitMq((context, rabbit) =>
            {
                rabbit.Host(host, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });
                rabbit.UseMessageRetry(retry => retry.Interval(3, TimeSpan.FromSeconds(5)));
                rabbit.ConfigureEndpoints(context);
            });
        });
        return services;
    }
}
