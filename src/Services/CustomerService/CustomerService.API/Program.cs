using BuildingBlocks.Infrastructure;
using BuildingBlocks.Observability;
using CustomerService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("customer-service");
builder.Services.AddKeyloopTelemetry("customer-service", builder.Configuration);
builder.Services.AddCustomerModule(builder.Configuration);

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CustomerDbContext>().InitializeAsync(CancellationToken.None);
}

app.UseKeyloopDefaults();
app.MapKeyloopMetrics();
app.Run();

public partial class Program;
