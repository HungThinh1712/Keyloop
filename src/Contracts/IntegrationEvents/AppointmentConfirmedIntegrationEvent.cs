namespace IntegrationEvents;

public sealed record AppointmentConfirmedIntegrationEvent : IntegrationEvent
{
    public Guid AppointmentId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerEmail { get; init; } = string.Empty;
    public Guid DealershipId { get; init; }
    public DateTime StartTimeUtc { get; init; }
    public DateTime EndTimeUtc { get; init; }
}

public sealed record AppointmentCancelledIntegrationEvent : IntegrationEvent
{
    public Guid AppointmentId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerEmail { get; init; } = string.Empty;
}

