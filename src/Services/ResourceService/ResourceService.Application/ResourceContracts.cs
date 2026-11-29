namespace ResourceService.Application;

public sealed record ReserveResourceCommand(
    Guid SagaId,
    Guid DealershipId,
    DateTime StartTimeUtc,
    DateTime EndTimeUtc,
    IReadOnlyCollection<string> RequiredQualifications,
    IReadOnlyCollection<string> RequiredCapabilities,
    string TimeZoneId);

public sealed record ReservationResult(
    bool Succeeded,
    int StatusCode,
    string? Detail,
    Guid? ReservationId,
    Guid? TechnicianId,
    Guid? ServiceBayId,
    DateTime? ExpiresAtUtc);

