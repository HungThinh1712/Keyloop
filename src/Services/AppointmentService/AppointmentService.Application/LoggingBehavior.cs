using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppointmentService.Domain;
using BuildingBlocks.Domain;
using BuildingBlocks.Observability;
using FluentValidation;
using IntegrationEvents;
using MediatR;
using Microsoft.Extensions.Logging;

namespace AppointmentService.Application;

public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var started = DateTime.UtcNow;
        var response = await next();
        var elapsed = DateTime.UtcNow - started;
        _logger.LogInformation("Handled {RequestName} in {ElapsedMs} ms", typeof(TRequest).Name, elapsed.TotalMilliseconds);
        if (elapsed > TimeSpan.FromMilliseconds(500))
        {
            _logger.LogWarning("Slow request {RequestName} took {ElapsedMs} ms", typeof(TRequest).Name, elapsed.TotalMilliseconds);
        }

        return response;
    }
}

public sealed class AppointmentBookingSaga :
    IRequestHandler<CreateAppointmentCommand, BookingResponse>,
    IRequestHandler<CancelAppointmentCommand, BookingResponse>,
    IRequestHandler<CompleteAppointmentCommand, BookingResponse>,
    IRequestHandler<GetAppointmentByIdQuery, AppointmentView?>,
    IRequestHandler<GetAppointmentsQuery, PageResult<AppointmentView>>,
    IRequestHandler<GetCustomerAppointmentsQuery, PageResult<AppointmentView>>,
    IRequestHandler<GetDealershipAppointmentsQuery, PageResult<AppointmentView>>,
    IRequestHandler<GetAvailableSlotsQuery, IReadOnlyList<SlotView>>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IAppointmentRepository _repository;
    private readonly IReadOnlyList<IBookingPrecheck> _prechecks;
    private readonly IResourceGateway _resources;
    private readonly IDealershipGateway _dealerships;
    private readonly IClock _clock;

    public AppointmentBookingSaga(IAppointmentRepository repository, IEnumerable<IBookingPrecheck> prechecks, IResourceGateway resources, IDealershipGateway dealerships, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(prechecks);
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(dealerships);
        ArgumentNullException.ThrowIfNull(clock);
        _repository = repository;
        _prechecks = prechecks.ToArray();
        _resources = resources;
        _dealerships = dealerships;
        _clock = clock;
    }

    public async Task<BookingResponse> Handle(CreateAppointmentCommand command, CancellationToken cancellationToken)
    {
        if (command.CallerRole == "CUSTOMER" && command.CallerId != command.CustomerId)
        {
            return new BookingResponse(403, "A customer can book only for themselves.", false);
        }

        var hash = Hash(command);
        var existing = await _repository.FindSagaAsync(command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestHash != hash)
            {
                return new BookingResponse(409, "This idempotency key was already used with a different request.", false);
            }

            if (existing.Step is SagaStep.Confirmed or SagaStep.Failed)
            {
                return new BookingResponse(existing.ResponseStatus, existing.ResponseBody, true);
            }
        }

        var now = _clock.UtcNow;
        var saga = existing ?? BookingSagaState.Start(Guid.NewGuid(), command.IdempotencyKey, hash, command.CustomerId, command.VehicleId, command.DealershipId, command.ServiceTypeId, command.StartTimeUtc, command.CallerId, command.CallerRole, now);
        if (existing is null)
        {
            await _repository.AddSagaAsync(saga, cancellationToken);
        }

        var context = new BookingContext();
        foreach (var precheck in _prechecks)
        {
            var rejection = await precheck.RejectAsync(command, context, cancellationToken);
            if (rejection is not null)
            {
                var status = rejection.Contains("not found", StringComparison.OrdinalIgnoreCase) ? 404 : 422;
                saga.MarkFailed(rejection, status, _clock.UtcNow);
                await _repository.SaveAndPublishAsync([], saga.Id, cancellationToken);
                BookingMetrics.SagaFailure.Add(1);
                return new BookingResponse(status, rejection, false);
            }
        }

        var service = context.Service!;
        var end = command.StartTimeUtc.AddMinutes(service.DurationMinutes);
        if (!ScheduleCoverage.Covers(service.Hours, command.StartTimeUtc, end, service.TimeZoneId))
        {
            saga.MarkFailed("The visit is outside dealership hours.", 422, _clock.UtcNow);
            await _repository.SaveAndPublishAsync([], saga.Id, cancellationToken);
            return new BookingResponse(422, "The visit is outside dealership hours.", false);
        }

        if (saga.Step == SagaStep.Started)
        {
            var hold = await _resources.ReserveAsync(saga.Id, command.DealershipId, command.StartTimeUtc, end, service.Qualifications, service.Capabilities, service.TimeZoneId, cancellationToken);
            if (!hold.Succeeded || hold.ReservationId is null || hold.TechnicianId is null || hold.ServiceBayId is null)
            {
                saga.MarkFailed(hold.Detail ?? "Resources are not available.", 409, _clock.UtcNow);
                await _repository.SaveAndPublishAsync([], saga.Id, cancellationToken);
                BookingMetrics.BookingConflict.Add(1);
                return new BookingResponse(409, hold.Detail ?? "Resources are not available.", false);
            }

            saga.MarkReserved(hold.ReservationId.Value, hold.TechnicianId.Value, hold.ServiceBayId.Value, _clock.UtcNow);
            await _repository.SaveAndPublishAsync([], saga.Id, cancellationToken);
        }

        Appointment? appointment = saga.AppointmentId is null ? null : await _repository.FindAppointmentAsync(saga.AppointmentId.Value, cancellationToken);
        if (appointment is null)
        {
            appointment = Appointment.Request(Guid.NewGuid(), command.CustomerId, command.VehicleId, command.DealershipId, command.ServiceTypeId, command.StartTimeUtc, end, context.Customer!.Email, _clock.UtcNow);
            await _repository.AddAppointmentAsync(appointment, cancellationToken);
            saga.MarkPending(appointment.Id, _clock.UtcNow);
            await _repository.SaveAndPublishAsync([], saga.Id, cancellationToken);
        }

        var confirmed = await _resources.ConfirmAsync(saga.ReservationId!.Value, cancellationToken);
        if (!confirmed)
        {
            appointment.MarkFailed(_clock.UtcNow);
            saga.MarkFailed("The resource hold expired before it could be confirmed.", 409, _clock.UtcNow);
            await _repository.SaveAndPublishAsync([], saga.Id, cancellationToken);
            await _resources.ReleaseAsync(saga.ReservationId.Value, cancellationToken);
            BookingMetrics.SagaFailure.Add(1);
            return new BookingResponse(409, "The resource hold expired before it could be confirmed.", false);
        }

        if (appointment.Status == AppointmentStatus.Pending)
        {
            appointment.Confirm(saga.TechnicianId!.Value, saga.ServiceBayId!.Value, saga.ReservationId.Value, _clock.UtcNow);
        }

        var view = ToView(appointment);
        var body = JsonSerializer.Serialize(view, JsonOptions);
        saga.MarkConfirmed(201, body, _clock.UtcNow);
        await _repository.SaveAndPublishAsync(appointment.DequeueEvents(), saga.Id, cancellationToken);
        BookingMetrics.BookingSuccess.Add(1);
        return new BookingResponse(201, body, false);
    }

    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        var incomplete = await _repository.IncompleteAsync(cancellationToken);
        foreach (var saga in incomplete)
        {
            var command = new CreateAppointmentCommand(saga.CustomerId, saga.VehicleId, saga.DealershipId, saga.ServiceTypeId, saga.StartTimeUtc, saga.IdempotencyKey, saga.CallerRole, saga.CallerId);
            await Handle(command, cancellationToken);
        }
    }

    public async Task<BookingResponse> Handle(CancelAppointmentCommand command, CancellationToken cancellationToken)
    {
        var appointment = await _repository.FindAppointmentAsync(command.AppointmentId, cancellationToken);
        if (appointment is null)
        {
            return new BookingResponse(404, "Appointment was not found.", false);
        }

        if (command.CallerRole == "CUSTOMER" && command.CallerId != appointment.CustomerId)
        {
            return new BookingResponse(403, "A customer can cancel only their own appointment.", false);
        }

        appointment.Cancel(_clock.UtcNow);
        await _repository.SaveAndPublishAsync(appointment.DequeueEvents(), appointment.Id, cancellationToken);
        if (appointment.ResourceReservationId is not null)
        {
            await _resources.ReleaseAsync(appointment.ResourceReservationId.Value, cancellationToken);
        }

        return new BookingResponse(200, JsonSerializer.Serialize(ToView(appointment), JsonOptions), false);
    }

    public async Task<BookingResponse> Handle(CompleteAppointmentCommand command, CancellationToken cancellationToken)
    {
        var appointment = await _repository.FindAppointmentAsync(command.AppointmentId, cancellationToken);
        if (appointment is null)
        {
            return new BookingResponse(404, "Appointment was not found.", false);
        }

        appointment.Complete(_clock.UtcNow);
        await _repository.SaveAndPublishAsync([], appointment.Id, cancellationToken);
        return new BookingResponse(200, JsonSerializer.Serialize(ToView(appointment), JsonOptions), false);
    }

    public async Task<AppointmentView?> Handle(GetAppointmentByIdQuery query, CancellationToken cancellationToken)
    {
        var appointment = await _repository.FindAppointmentAsync(query.Id, cancellationToken);
        if (appointment is null)
        {
            return null;
        }

        if (query.CallerRole == "CUSTOMER" && query.CallerId != appointment.CustomerId)
        {
            return null;
        }

        return ToView(appointment);
    }

    public Task<PageResult<AppointmentView>> Handle(GetAppointmentsQuery query, CancellationToken cancellationToken)
        => _repository.SearchAsync(null, null, query.Page, query.PageSize, cancellationToken);

    public Task<PageResult<AppointmentView>> Handle(GetCustomerAppointmentsQuery query, CancellationToken cancellationToken)
    {
        var customerId = query.CallerRole == "CUSTOMER" ? query.CallerId : query.CustomerId;
        return _repository.SearchAsync(customerId, null, query.Page, query.PageSize, cancellationToken);
    }

    public Task<PageResult<AppointmentView>> Handle(GetDealershipAppointmentsQuery query, CancellationToken cancellationToken)
        => _repository.SearchAsync(null, query.DealershipId, query.Page, query.PageSize, cancellationToken);

    public async Task<IReadOnlyList<SlotView>> Handle(GetAvailableSlotsQuery query, CancellationToken cancellationToken)
    {
        var service = await _dealerships.GetServiceTypeAsync(query.DealershipId, query.ServiceTypeId, cancellationToken);
        if (service is null)
        {
            return [];
        }

        return await _resources.GetAvailabilityAsync(query.DealershipId, query.Date, service.DurationMinutes, service.Qualifications, service.Capabilities, service.TimeZoneId, cancellationToken);
    }

    private static string Hash(CreateAppointmentCommand command)
    {
        var raw = $"{command.CustomerId:N}|{command.VehicleId:N}|{command.DealershipId:N}|{command.ServiceTypeId:N}|{command.StartTimeUtc.Ticks}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }

    public static AppointmentView ToView(Appointment appointment) => new(
        appointment.Id,
        appointment.CustomerId,
        appointment.VehicleId,
        appointment.DealershipId,
        appointment.ServiceTypeId,
        appointment.TechnicianId,
        appointment.ServiceBayId,
        appointment.ResourceReservationId,
        appointment.StartTimeUtc,
        appointment.EndTimeUtc,
        appointment.Status.ToString());
}
