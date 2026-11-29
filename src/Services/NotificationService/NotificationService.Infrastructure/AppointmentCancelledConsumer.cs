using IntegrationEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NotificationService.Domain;

namespace NotificationService.Infrastructure;

public sealed class AppointmentCancelledConsumer : IConsumer<AppointmentCancelledIntegrationEvent>
{
    private readonly NotificationDbContext _db;
    private readonly ILogger<AppointmentCancelledConsumer> _logger;

    public AppointmentCancelledConsumer(NotificationDbContext db, ILogger<AppointmentCancelledConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<AppointmentCancelledIntegrationEvent> context)
    {
        var message = context.Message;
        if (await _db.Notifications.AnyAsync(item => item.MessageId == message.MessageId, context.CancellationToken))
        {
            return;
        }

        _logger.LogInformation("Mock cancellation email accepted for appointment {AppointmentId}", message.AppointmentId);
        _db.Notifications.Add(NotificationRecord.Sent(message.MessageId, message.AppointmentId, "Cancelled", DateTime.UtcNow));
        await _db.SaveChangesAsync(context.CancellationToken);
    }
}

public static class NotificationModule
{
    public static IServiceCollection AddNotificationModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=notificationdb;Username=keyloop;Password=keyloop";
        services.AddDbContext<NotificationDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }
}
