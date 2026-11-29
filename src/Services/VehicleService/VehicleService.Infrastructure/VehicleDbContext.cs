using IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VehicleService.Application;
using VehicleService.Domain;

namespace VehicleService.Infrastructure;

public sealed class VehicleDbContext : DbContext
{
    public VehicleDbContext(DbContextOptions<VehicleDbContext> options) : base(options)
    {
    }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var vehicle = modelBuilder.Entity<Vehicle>();
        vehicle.HasKey(item => item.Id);
        vehicle.HasIndex(item => item.Vin).IsUnique();
        vehicle.Property(item => item.Vin).HasMaxLength(17).IsRequired();
        vehicle.Ignore(item => item.DomainEvents);
        vehicle.HasData(Vehicle.Register(DemoCatalog.VehicleId, DemoCatalog.Vin, DemoCatalog.CustomerId, "Honda", "Accord", 2022));
    }
}

internal sealed class VehicleStore : IVehicleReader, IVehicleWriter
{
    private readonly VehicleDbContext _db;

    public VehicleStore(VehicleDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public Task<VehicleSummary?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return _db.Vehicles.AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new VehicleSummary(item.Id, item.Vin, item.OwnerCustomerId, item.Make, item.Model, item.Year))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<VehicleSummary> RegisterAsync(Guid id, string vin, Guid ownerCustomerId, string make, string model, int year, CancellationToken cancellationToken)
    {
        var vehicle = Vehicle.Register(id == Guid.Empty ? Guid.NewGuid() : id, vin, ownerCustomerId, make, model, year);
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync(cancellationToken);
        return new VehicleSummary(vehicle.Id, vehicle.Vin, vehicle.OwnerCustomerId, vehicle.Make, vehicle.Model, vehicle.Year);
    }
}

