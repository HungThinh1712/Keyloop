namespace VehicleService.Application;

public sealed record VehicleSummary(Guid Id, string Vin, Guid OwnerCustomerId, string Make, string Model, int Year);

public interface IVehicleReader
{
    Task<VehicleSummary?> GetAsync(Guid id, CancellationToken cancellationToken);
}

public interface IVehicleWriter
{
    Task<VehicleSummary> RegisterAsync(Guid id, string vin, Guid ownerCustomerId, string make, string model, int year, CancellationToken cancellationToken);
}
