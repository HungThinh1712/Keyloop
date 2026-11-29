using BuildingBlocks.Domain;

namespace DealershipService.Domain;

public sealed class Dealership : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string TimeZoneId { get; private set; } = string.Empty;

    private Dealership()
    {
    }

    public Dealership(Guid id, string name, string timeZoneId) : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        Name = name.Trim();
        TimeZoneId = timeZoneId;
    }
}

public sealed class ServiceType
{
    public Guid Id { get; private set; }
    public Guid DealershipId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int DurationMinutes { get; private set; }

    private ServiceType()
    {
    }

    public ServiceType(Guid id, Guid dealershipId, string name, int durationMinutes)
    {
        if (durationMinutes <= 0)
        {
            throw new DomainException("Service duration must be positive.", 400);
        }

        Id = id;
        DealershipId = dealershipId;
        Name = name.Trim();
        DurationMinutes = durationMinutes;
    }
}

