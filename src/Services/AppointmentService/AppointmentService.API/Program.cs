using AppointmentService.Infrastructure;
using BuildingBlocks.Infrastructure;
using BuildingBlocks.Messaging;
using BuildingBlocks.Observability;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("appointment-service");
builder.Services.AddKeyloopTelemetry("appointment-service", builder.Configuration);
builder.Services.AddAppointmentModule(builder.Configuration);
builder.Services.AddKeyloopMessaging<AppointmentDbContext>(builder.Configuration);

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppointmentDbContext>().Database.EnsureCreatedAsync();
}

app.UseKeyloopDefaults();
app.MapKeyloopMetrics();
app.Run();

public partial class Program;
