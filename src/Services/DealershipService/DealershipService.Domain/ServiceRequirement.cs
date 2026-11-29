using BuildingBlocks.Domain;

namespace DealershipService.Domain;

public sealed class ServiceRequirement
{
    public Guid Id { get; private set; }
    public Guid ServiceTypeId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;

    private ServiceRequirement()
    {
    }

    public ServiceRequirement(Guid id, Guid serviceTypeId, string kind, string code)
    {
        Id = id;
        ServiceTypeId = serviceTypeId;
        Kind = kind;
        Code = code.Trim().ToUpperInvariant();
    }
}

public sealed class OpeningHour
{
    public Guid Id { get; private set; }
    public Guid DealershipId { get; private set; }
    public DayOfWeek Day { get; private set; }
    public TimeOnly StartLocal { get; private set; }
    public TimeOnly EndLocal { get; private set; }

    private OpeningHour()
    {
    }

    public OpeningHour(Guid id, Guid dealershipId, DayOfWeek day, TimeOnly startLocal, TimeOnly endLocal)
    {
        if (endLocal <= startLocal)
        {
            throw new DomainException("Opening hours must end after they start.", 400);
        }

        Id = id;
        DealershipId = dealershipId;
        Day = day;
        StartLocal = startLocal;
        EndLocal = endLocal;
    }
}
