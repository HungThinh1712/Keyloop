using BuildingBlocks.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.AddKeyloopDefaults("api-gateway");
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("api", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.PermitLimit = 100;
        limiter.QueueLimit = 0;
    });
});
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.AllowAnyHeader().AllowAnyMethod().WithOrigins("http://localhost:3000")));

var app = builder.Build();
app.UseCors();
app.UseMiddleware<CorrelationMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapPost("/dev/token", (DevTokenRequest request, DevTokenIssuer issuer) =>
    {
        var allowed = new[] { "CUSTOMER", "SERVICE_ADVISOR", "ADMIN" };
        if (!allowed.Contains(request.Role))
        {
            return Results.BadRequest(new { title = "Unknown role" });
        }

        var subject = request.Subject == Guid.Empty ? IntegrationEvents.DemoCatalog.CustomerId : request.Subject;
        var token = issuer.CreateToken(subject.ToString(), request.Role, TimeSpan.FromHours(8));
        return Results.Ok(new { accessToken = token, expiresInSeconds = 28800 });
    }).AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapReverseProxy().RequireRateLimiting("api");
app.Run();

public sealed record DevTokenRequest(string Role, Guid Subject);
public partial class Program;
