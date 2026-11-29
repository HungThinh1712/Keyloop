using BuildingBlocks.Domain;

namespace AppointmentService.Domain;

public sealed class Appointment : AggregateRoot
{
    public Guid CustomerId { get; private set; }
    public Guid VehicleId { get; private set; }
    public Guid DealershipId { get; private set; }
    public Guid ServiceTypeId { get; private set; }
    public Guid? TechnicianId { get; private set; }
    public Guid? ServiceBayId { get; private set; }
    public Guid? ResourceReservationId { get; private set; }
    public DateTime StartTimeUtc { get; private set; }
    public DateTime EndTimeUtc { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public int Version { get; private set; }
    public string CustomerEmail { get; private set; } = string.Empty;

    private Appointment()
    {
    }

    private Appointment(Guid id) : base(id)
    {
    }

    public static Appointment Request(Guid id, Guid customerId, Guid vehicleId, Guid dealershipId, Guid serviceTypeId, DateTime startUtc, DateTime endUtc, string customerEmail, DateTime now)
    {
        if (endUtc <= startUtc)
        {
            throw new DomainException("End time must be after start time.", 400);
        }

        return new Appointment(id)
        {
            CustomerId = customerId,
            VehicleId = vehicleId,
            DealershipId = dealershipId,
            ServiceTypeId = serviceTypeId,
            StartTimeUtc = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc),
            EndTimeUtc = DateTime.SpecifyKind(endUtc, DateTimeKind.Utc),
            CustomerEmail = customerEmail,
            Status = AppointmentStatus.Pending,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void Confirm(Guid technicianId, Guid serviceBayId, Guid reservationId, DateTime now)
    {
        if (Status != AppointmentStatus.Pending)
        {
            throw new DomainException("Only a pending appointment can be confirmed.");
        }

        if (technicianId == Guid.Empty || serviceBayId == Guid.Empty || reservationId == Guid.Empty)
        {
            throw new DomainException("A confirmed appointment requires a technician, a service bay, and a reservation.");
        }

        TechnicianId = technicianId;
        ServiceBayId = serviceBayId;
        ResourceReservationId = reservationId;
        Status = AppointmentStatus.Confirmed;
        UpdatedAtUtc = now;
        Version++;
        Raise(new AppointmentConfirmedDomainEvent(Guid.NewGuid(), now, Id, CustomerId, CustomerEmail, DealershipId, StartTimeUtc, EndTimeUtc));
    }

    public void Cancel(DateTime now)
    {
        if (Status != AppointmentStatus.Confirmed)
        {
            throw new DomainException("Only a confirmed appointment can be cancelled.");
        }

        Status = AppointmentStatus.Cancelled;
        UpdatedAtUtc = now;
        Version++;
        Raise(new AppointmentCancelledDomainEvent(Guid.NewGuid(), now, Id, CustomerId, CustomerEmail));
    }

    public void Complete(DateTime now)
    {
        if (Status != AppointmentStatus.Confirmed)
        {
            throw new DomainException("Only a confirmed appointment can be completed.");
        }

        Status = AppointmentStatus.Completed;
        UpdatedAtUtc = now;
        Version++;
    }

    public void MarkFailed(DateTime now)
    {
        if (Status is AppointmentStatus.Completed or AppointmentStatus.Cancelled or AppointmentStatus.Failed)
        {
            throw new DomainException("This appointment can no longer be marked failed.");
        }

        Status = AppointmentStatus.Failed;
        UpdatedAtUtc = now;
        Version++;
    }
}

public sealed class BookingSagaState
{
    public Guid Id { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public SagaStep Step { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid VehicleId { get; private set; }
    public Guid DealershipId { get; private set; }
    public Guid ServiceTypeId { get; private set; }
    public DateTime StartTimeUtc { get; private set; }
    public Guid CallerId { get; private set; }
    public string CallerRole { get; private set; } = string.Empty;
    public Guid? ReservationId { get; private set; }
    public Guid? TechnicianId { get; private set; }
    public Guid? ServiceBayId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public string? FailureReason { get; private set; }
    public int ResponseStatus { get; private set; }
    public string ResponseBody { get; private set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; private set; }

    private BookingSagaState()
    {
    }

    public static BookingSagaState Start(Guid id, string idempotencyKey, string requestHash, Guid customerId, Guid vehicleId, Guid dealershipId, Guid serviceTypeId, DateTime startTimeUtc, Guid callerId, string callerRole, DateTime now)
        => new()
        {
            Id = id,
            IdempotencyKey = idempotencyKey,
            RequestHash = requestHash,
            CustomerId = customerId,
            VehicleId = vehicleId,
            DealershipId = dealershipId,
            ServiceTypeId = serviceTypeId,
            StartTimeUtc = startTimeUtc,
            CallerId = callerId,
            CallerRole = callerRole,
            Step = SagaStep.Started,
            UpdatedAtUtc = now
        };

    public void MarkReserved(Guid reservationId, Guid technicianId, Guid serviceBayId, DateTime now)
    {
        ReservationId = reservationId;
        TechnicianId = technicianId;
        ServiceBayId = serviceBayId;
        Step = SagaStep.Reserved;
        UpdatedAtUtc = now;
    }

    public void MarkPending(Guid appointmentId, DateTime now)
    {
        AppointmentId = appointmentId;
        Step = SagaStep.PendingSaved;
        UpdatedAtUtc = now;
    }

    public void MarkConfirmed(int statusCode, string body, DateTime now)
    {
        Step = SagaStep.Confirmed;
        ResponseStatus = statusCode;
        ResponseBody = body;
        UpdatedAtUtc = now;
    }

    public void MarkFailed(string reason, int statusCode, DateTime now)
    {
        Step = SagaStep.Failed;
        FailureReason = reason;
        ResponseStatus = statusCode;
        ResponseBody = reason;
        UpdatedAtUtc = now;
    }
}
