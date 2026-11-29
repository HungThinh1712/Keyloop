namespace IntegrationEvents;

public sealed record AppointmentCompletedIntegrationEvent : IntegrationEvent
{
    public Guid AppointmentId { get; init; }
    public Guid CustomerId { get; init; }
}

public sealed record ResourceReservedIntegrationEvent : IntegrationEvent
{
    public Guid ReservationId { get; init; }
    public Guid TechnicianId { get; init; }
    public Guid ServiceBayId { get; init; }
}

