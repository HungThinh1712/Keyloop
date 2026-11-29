namespace NotificationService.Domain;

public sealed class NotificationRecord
{
    public Guid Id { get; private set; }
    public Guid MessageId { get; private set; }
    public Guid AppointmentId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private NotificationRecord()
    {
    }

    public static NotificationRecord Sent(Guid messageId, Guid appointmentId, string kind, DateTime now)
        => new()
        {
            Id = Guid.NewGuid(),
            MessageId = messageId,
            AppointmentId = appointmentId,
            Kind = kind,
            Status = "Sent",
            CreatedAtUtc = now
        };
}
