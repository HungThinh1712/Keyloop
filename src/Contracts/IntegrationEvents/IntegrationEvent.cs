namespace IntegrationEvents;

public abstract record IntegrationEvent
{
    public Guid MessageId { get; init; } = Guid.NewGuid();

    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;

    public Guid CorrelationId { get; init; }

    public Guid CausationId { get; init; }

    public int Version { get; init; } = 1;
}

public sealed record AppointmentRequestedIntegrationEvent : IntegrationEvent
{
    public Guid AppointmentId { get; init; }
    public Guid CustomerId { get; init; }
    public Guid DealershipId { get; init; }
    public DateTime StartTimeUtc { get; init; }
}

