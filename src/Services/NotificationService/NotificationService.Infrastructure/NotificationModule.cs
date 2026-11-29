using IntegrationEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NotificationService.Domain;

namespace NotificationService.Infrastructure;

public sealed class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options)
    {
    }

    public DbSet<NotificationRecord> Notifications => Set<NotificationRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotificationRecord>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => item.MessageId).IsUnique();
        });
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}

public sealed class AppointmentConfirmedConsumer : IConsumer<AppointmentConfirmedIntegrationEvent>
{
    private readonly NotificationDbContext _db;
    private readonly ILogger<AppointmentConfirmedConsumer> _logger;

    public AppointmentConfirmedConsumer(NotificationDbContext db, ILogger<AppointmentConfirmedConsumer> logger)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(logger);
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<AppointmentConfirmedIntegrationEvent> context)
    {
        var message = context.Message;
        var seen = await _db.Notifications.AnyAsync(item => item.MessageId == message.MessageId, context.CancellationToken);
        if (seen)
        {
            return;
        }

        _logger.LogInformation("Mock email accepted for appointment {AppointmentId}", message.AppointmentId);
        _db.Notifications.Add(NotificationRecord.Sent(message.MessageId, message.AppointmentId, "Confirmed", DateTime.UtcNow));
        await _db.SaveChangesAsync(context.CancellationToken);
    }
}

