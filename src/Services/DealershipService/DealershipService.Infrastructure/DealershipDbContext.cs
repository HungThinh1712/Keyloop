using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using DealershipService.Application;
using DealershipService.Domain;
using IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DealershipService.Infrastructure;

public sealed class DealershipDbContext : DbContext
{
    public DealershipDbContext(DbContextOptions<DealershipDbContext> options) : base(options)
    {
    }

    public DbSet<Dealership> Dealerships => Set<Dealership>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<ServiceRequirement> ServiceRequirements => Set<ServiceRequirement>();
    public DbSet<OpeningHour> OpeningHours => Set<OpeningHour>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Dealership>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Ignore(item => item.DomainEvents);
            entity.HasData(new Dealership(DemoCatalog.DealershipId, "Keyloop City", DemoCatalog.TimeZoneId));
        });
        modelBuilder.Entity<ServiceType>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasData(new ServiceType(DemoCatalog.ServiceTypeId, DemoCatalog.DealershipId, "Oil change", 60));
        });
        modelBuilder.Entity<ServiceRequirement>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasData(
                new ServiceRequirement(Guid.Parse("44444444-4444-4444-4444-444444444451"), DemoCatalog.ServiceTypeId, "Qualification", "OIL"),
                new ServiceRequirement(Guid.Parse("44444444-4444-4444-4444-444444444452"), DemoCatalog.ServiceTypeId, "Capability", "LIFT"));
        });
        modelBuilder.Entity<OpeningHour>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Day).HasConversion<int>();
            var hours = Enum.GetValues<DayOfWeek>()
                .Where(day => day is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                .Select((day, index) => new OpeningHour(
                    Guid.Parse($"44444444-4444-4444-4444-44444444446{index}"),
                    DemoCatalog.DealershipId,
                    day,
                    new TimeOnly(8, 0),
                    new TimeOnly(17, 0)))
                .ToArray();
            entity.HasData(hours);
        });
    }
}

internal sealed class DealershipReader : IDealershipReader, IDealershipCache
{
    private readonly DealershipDbContext _db;
    private readonly CacheAside _cache;
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

    public DealershipReader(DealershipDbContext db, CacheAside cache)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(cache);
        _db = db;
        _cache = cache;
    }

    public Task<ServiceTypeSnapshot?> GetServiceTypeAsync(Guid dealershipId, Guid serviceTypeId, CancellationToken cancellationToken)
    {
        var key = $"dealership:{dealershipId}:service-type:{serviceTypeId}";
        return _cache.GetOrCreateAsync(key, token => LoadAsync(dealershipId, serviceTypeId, token), Ttl, cancellationToken);
    }

    public Task RemoveServiceTypeAsync(Guid dealershipId, Guid serviceTypeId)
    {
        return _cache.RemoveAsync($"dealership:{dealershipId}:service-type:{serviceTypeId}");
    }

    private async Task<ServiceTypeSnapshot?> LoadAsync(Guid dealershipId, Guid serviceTypeId, CancellationToken cancellationToken)
    {
        var dealership = await _db.Dealerships.AsNoTracking().FirstOrDefaultAsync(item => item.Id == dealershipId, cancellationToken);
        var serviceType = await _db.ServiceTypes.AsNoTracking().FirstOrDefaultAsync(item => item.Id == serviceTypeId && item.DealershipId == dealershipId, cancellationToken);
        if (dealership is null || serviceType is null)
        {
            return null;
        }

        var requirements = await _db.ServiceRequirements.AsNoTracking().Where(item => item.ServiceTypeId == serviceTypeId).ToListAsync(cancellationToken);
        var hours = await _db.OpeningHours.AsNoTracking().Where(item => item.DealershipId == dealershipId).ToListAsync(cancellationToken);
        return new ServiceTypeSnapshot(
            dealership.Id,
            serviceType.Id,
            serviceType.Name,
            serviceType.DurationMinutes,
            dealership.TimeZoneId,
            requirements.Where(item => item.Kind == "Qualification").Select(item => item.Code).ToArray(),
            requirements.Where(item => item.Kind == "Capability").Select(item => item.Code).ToArray(),
            hours.Select(item => new DailyWindow(item.Day, item.StartLocal, item.EndLocal)).ToArray());
    }
}

