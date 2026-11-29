using BuildingBlocks.Domain;
using BuildingBlocks.Observability;
using IntegrationEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using ResourceService.Application;
using ResourceService.Domain;

namespace ResourceService.Infrastructure;

public static class ResourceModule
{
    public static IServiceCollection AddResourceModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? "Host=localhost;Port=5432;Database=resourcedb;Username=keyloop;Password=keyloop";
        services.AddDbContext<ResourceDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IResourceSelectionStrategy, LowestIdSelectionStrategy>();
        services.AddScoped<IResourceReservationService, ResourceReservationService>();
        return services;
    }

    public static async Task EnsureConstraintsAsync(this ResourceDbContext db, CancellationToken cancellationToken)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE EXTENSION IF NOT EXISTS btree_gist;
            ALTER TABLE "Reservations" ADD COLUMN IF NOT EXISTS period tstzrange
              GENERATED ALWAYS AS (tstzrange("StartTimeUtc", "EndTimeUtc", '[)')) STORED;
            DO $$
            BEGIN
              IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'reservations_technician_no_overlap') THEN
                ALTER TABLE "Reservations" ADD CONSTRAINT reservations_technician_no_overlap
                EXCLUDE USING gist ("TechnicianId" WITH =, period WITH &&)
                WHERE ("Status" IN ('Held', 'Confirmed'));
              END IF;
              IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'reservations_bay_no_overlap') THEN
                ALTER TABLE "Reservations" ADD CONSTRAINT reservations_bay_no_overlap
                EXCLUDE USING gist ("ServiceBayId" WITH =, period WITH &&)
                WHERE ("Status" IN ('Held', 'Confirmed'));
              END IF;
            END $$;
            """, cancellationToken);
    }
}
