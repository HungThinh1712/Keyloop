using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Serilog;

namespace BuildingBlocks.Infrastructure;

public static class KeyloopHost
{
    public static WebApplicationBuilder AddKeyloopDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Host.UseSerilog((context, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Service", serviceName)
            .WriteTo.Console());

        builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
        builder.Services.AddSingleton<DevTokenIssuer>();
        var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
            });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy("Staff", policy => policy.RequireRole("SERVICE_ADVISOR", "ADMIN"));
            options.AddPolicy("BookingReader", policy => policy.RequireRole("CUSTOMER", "SERVICE_ADVISOR", "ADMIN", "SERVICE"));
            options.AddPolicy("CatalogWriter", policy => policy.RequireRole("ADMIN"));
            options.AddPolicy("InternalOrStaff", policy => policy.RequireRole("SERVICE", "SERVICE_ADVISOR", "ADMIN"));
            options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
        });
        builder.Services.AddProblemDetails();
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddHealthChecks();
        return builder;
    }

    public static WebApplication UseKeyloopDefaults(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseMiddleware<CorrelationMiddleware>();
        app.UseMiddleware<ExceptionMiddleware>();
        app.UseSerilogRequestLogging();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health");
        return app;
    }
}
