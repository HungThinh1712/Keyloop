using BuildingBlocks.Domain;

namespace ResourceService.Domain;

public sealed class ResourceReservation : AggregateRoot
{
    public Guid SagaId { get; private set; }
    public Guid DealershipId { get; private set; }
    public Guid TechnicianId { get; private set; }
    public Guid ServiceBayId { get; private set; }
    public DateTime StartTimeUtc { get; private set; }
    public DateTime EndTimeUtc { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }

    private ResourceReservation()
    {
    }

    private ResourceReservation(Guid id) : base(id)
    {
    }

    public static ResourceReservation Hold(
        Guid id,
        Guid sagaId,
        Guid dealershipId,
        Guid technicianId,
        Guid serviceBayId,
        DateTime startTimeUtc,
        DateTime endTimeUtc,
        DateTime expiresAtUtc)
    {
        if (endTimeUtc <= startTimeUtc)
        {
            throw new DomainException("Reservation end must be after start.", 400);
        }

        return new ResourceReservation(id)
        {
            SagaId = sagaId,
            DealershipId = dealershipId,
            TechnicianId = technicianId,
            ServiceBayId = serviceBayId,
            StartTimeUtc = DateTime.SpecifyKind(startTimeUtc, DateTimeKind.Utc),
            EndTimeUtc = DateTime.SpecifyKind(endTimeUtc, DateTimeKind.Utc),
            ExpiresAtUtc = DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc),
            Status = ReservationStatus.Held
        };
    }

    public void Confirm(DateTime utcNow)
    {
        if (Status == ReservationStatus.Confirmed)
        {
            return;
        }

        if (Status != ReservationStatus.Held || ExpiresAtUtc <= utcNow)
        {
            throw new DomainException("Only an unexpired hold can be confirmed.");
        }

        Status = ReservationStatus.Confirmed;
    }

    public void Release()
    {
        if (Status is ReservationStatus.Released or ReservationStatus.Expired)
        {
            return;
        }

        Status = ReservationStatus.Released;
    }

    public void Expire(DateTime utcNow)
    {
        if (Status == ReservationStatus.Held && ExpiresAtUtc <= utcNow)
        {
            Status = ReservationStatus.Expired;
        }
    }
}

public static class IntervalOverlap
{
    public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
        => startA < endB && endA > startB;
}

public interface IResourceSelectionStrategy
{
    (Guid TechnicianId, Guid ServiceBayId)? Select(IReadOnlyList<Guid> technicianIds, IReadOnlyList<Guid> serviceBayIds);
}

