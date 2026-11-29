using BuildingBlocks.Infrastructure;
using BuildingBlocks.Messaging;
using BuildingBlocks.Observability;
using ResourceService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("resource-service");
builder.Services.AddKeyloopTelemetry("resource-service", builder.Configuration);
builder.Services.AddResourceModule(builder.Configuration);
builder.Services.AddKeyloopMessaging<ResourceDbContext>(builder.Configuration);

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ResourceDbContext>().EnsureConstraintsAsync(CancellationToken.None);
}

app.UseKeyloopDefaults();
app.MapKeyloopMetrics();
app.Run();

public partial class Program;
