using BuildingBlocks.Domain;

namespace AppointmentService.Domain;

public enum AppointmentStatus
{
    Pending,
    Confirmed,
    Cancelled,
    Completed,
    Failed
}

public enum SagaStep
{
    Started,
    Reserved,
    PendingSaved,
    Confirmed,
    Failed
}

public sealed record AppointmentConfirmedDomainEvent(Guid EventId, DateTime OccurredAtUtc, Guid AppointmentId, Guid CustomerId, string CustomerEmail, Guid DealershipId, DateTime StartTimeUtc, DateTime EndTimeUtc) : IDomainEvent;

public sealed record AppointmentCancelledDomainEvent(Guid EventId, DateTime OccurredAtUtc, Guid AppointmentId, Guid CustomerId, string CustomerEmail) : IDomainEvent;

