using BuildingBlocks.Infrastructure;
using BuildingBlocks.Messaging;
using BuildingBlocks.Observability;
using NotificationService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("notification-service");
builder.Services.AddKeyloopTelemetry("notification-service", builder.Configuration);
builder.Services.AddNotificationModule(builder.Configuration);
builder.Services.AddKeyloopMessaging<NotificationDbContext>(builder.Configuration, bus =>
{
    bus.AddConsumer<AppointmentConfirmedConsumer>();
    bus.AddConsumer<AppointmentCancelledConsumer>();
});

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<NotificationDbContext>().Database.EnsureCreatedAsync();
}

app.UseKeyloopDefaults();
app.MapKeyloopMetrics();
app.Run();

public partial class Program;
