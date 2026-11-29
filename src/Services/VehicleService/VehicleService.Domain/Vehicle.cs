using System.Text.RegularExpressions;
using BuildingBlocks.Domain;

namespace VehicleService.Domain;

public sealed partial class Vehicle : AggregateRoot
{
    public string Vin { get; private set; } = string.Empty;
    public Guid OwnerCustomerId { get; private set; }
    public string Make { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public int Year { get; private set; }

    private Vehicle()
    {
    }

    private Vehicle(Guid id) : base(id)
    {
    }

    public static Vehicle Register(Guid id, string vin, Guid ownerCustomerId, string make, string model, int year)
    {
        var normalized = vin.Trim().ToUpperInvariant();
        if (!VinPattern().IsMatch(normalized))
        {
            throw new DomainException("VIN must be 17 characters and must not contain I, O, or Q.", 400);
        }

        if (ownerCustomerId == Guid.Empty)
        {
            throw new DomainException("A vehicle must have an owner.", 400);
        }

        return new Vehicle(id)
        {
            Vin = normalized,
            OwnerCustomerId = ownerCustomerId,
            Make = make.Trim(),
            Model = model.Trim(),
            Year = year
        };
    }

    [GeneratedRegex("^[A-HJ-NPR-Z0-9]{17}$")]
    private static partial Regex VinPattern();
}
