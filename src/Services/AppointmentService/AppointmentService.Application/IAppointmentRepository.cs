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

public interface IAppointmentRepository
{
    Task<BookingSagaState?> FindSagaAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task AddSagaAsync(BookingSagaState saga, CancellationToken cancellationToken);
    Task AddAppointmentAsync(Appointment appointment, CancellationToken cancellationToken);
    Task<Appointment?> FindAppointmentAsync(Guid id, CancellationToken cancellationToken);
    Task<PageResult<AppointmentView>> SearchAsync(Guid? customerId, Guid? dealershipId, int page, int pageSize, CancellationToken cancellationToken);
    Task SaveAndPublishAsync(IEnumerable<IDomainEvent> domainEvents, Guid correlationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingSagaState>> IncompleteAsync(CancellationToken cancellationToken);
}

public interface IBookingPrecheck
{
    Task<string?> RejectAsync(CreateAppointmentCommand command, BookingContext context, CancellationToken cancellationToken);
}

public sealed class BookingContext
{
    public CustomerView? Customer { get; set; }
    public VehicleView? Vehicle { get; set; }
    public ServiceView? Service { get; set; }
}

public sealed class CustomerExistsPrecheck : IBookingPrecheck
{
    private readonly ICustomerGateway _customers;

    public CustomerExistsPrecheck(ICustomerGateway customers)
    {
        ArgumentNullException.ThrowIfNull(customers);
        _customers = customers;
    }

    public async Task<string?> RejectAsync(CreateAppointmentCommand command, BookingContext context, CancellationToken cancellationToken)
    {
        context.Customer = await _customers.GetAsync(command.CustomerId, cancellationToken);
        return context.Customer is null ? "Customer was not found." : null;
    }
}

