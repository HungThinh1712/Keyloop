using BuildingBlocks.Infrastructure;
using BuildingBlocks.Observability;
using VehicleService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("vehicle-service");
builder.Services.AddKeyloopTelemetry("vehicle-service", builder.Configuration);
builder.Services.AddVehicleModule(builder.Configuration);

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<VehicleDbContext>().Database.EnsureCreatedAsync();
}

app.UseKeyloopDefaults();
app.MapKeyloopMetrics();
app.Run();

public partial class Program;
