using BuildingBlocks.Infrastructure;
using BuildingBlocks.Observability;
using DealershipService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("dealership-service");
builder.Services.AddKeyloopTelemetry("dealership-service", builder.Configuration);
builder.Services.AddDealershipModule(builder.Configuration);

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DealershipDbContext>().Database.EnsureCreatedAsync();
}

app.UseKeyloopDefaults();
app.MapKeyloopMetrics();
app.Run();

public partial class Program;
