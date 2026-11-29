namespace IntegrationEvents;

public sealed record ResourceReservationFailedIntegrationEvent : IntegrationEvent
{
    public Guid SagaId { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public sealed record ResourceReservationReleasedIntegrationEvent : IntegrationEvent
{
    public Guid ReservationId { get; init; }
}
