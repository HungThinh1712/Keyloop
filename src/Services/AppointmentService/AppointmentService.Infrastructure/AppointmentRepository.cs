using System.Net.Http.Json;
using System.Text.Json;
using AppointmentService.Application;
using AppointmentService.Domain;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using IntegrationEvents;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;

namespace AppointmentService.Infrastructure;

internal sealed class AppointmentRepository : IAppointmentRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly AppointmentDbContext _db;
    private readonly IPublishEndpoint _publish;

    public AppointmentRepository(AppointmentDbContext db, IPublishEndpoint publish)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(publish);
        _db = db;
        _publish = publish;
    }

    public Task<BookingSagaState?> FindSagaAsync(string idempotencyKey, CancellationToken cancellationToken)
        => _db.Sagas.FirstOrDefaultAsync(item => item.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task AddSagaAsync(BookingSagaState saga, CancellationToken cancellationToken)
    {
        _db.Sagas.Add(saga);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            _db.Entry(saga).State = EntityState.Detached;
        }
    }

    public async Task AddAppointmentAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<Appointment?> FindAppointmentAsync(Guid id, CancellationToken cancellationToken)
        => _db.Appointments.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<PageResult<AppointmentView>> SearchAsync(Guid? customerId, Guid? dealershipId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.Appointments.AsNoTracking().AsQueryable();
        if (customerId is not null)
        {
            query = query.Where(item => item.CustomerId == customerId);
        }

        if (dealershipId is not null)
        {
            query = query.Where(item => item.DealershipId == dealershipId);
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(item => item.StartTimeUtc).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PageResult<AppointmentView>(rows.Select(AppointmentBookingSaga.ToView).ToArray(), page, pageSize, total);
    }

    public async Task SaveAndPublishAsync(IEnumerable<IDomainEvent> domainEvents, Guid correlationId, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            switch (domainEvent)
            {
                case AppointmentConfirmedDomainEvent confirmed:
                    await _publish.Publish(new AppointmentConfirmedIntegrationEvent
                    {
                        MessageId = confirmed.EventId,
                        OccurredAtUtc = confirmed.OccurredAtUtc,
                        CorrelationId = correlationId,
                        CausationId = confirmed.AppointmentId,
                        AppointmentId = confirmed.AppointmentId,
                        CustomerId = confirmed.CustomerId,
                        CustomerEmail = confirmed.CustomerEmail,
                        DealershipId = confirmed.DealershipId,
                        StartTimeUtc = confirmed.StartTimeUtc,
                        EndTimeUtc = confirmed.EndTimeUtc
                    }, cancellationToken);
                    break;
                case AppointmentCancelledDomainEvent cancelled:
                    await _publish.Publish(new AppointmentCancelledIntegrationEvent
                    {
                        MessageId = cancelled.EventId,
                        OccurredAtUtc = cancelled.OccurredAtUtc,
                        CorrelationId = correlationId,
                        CausationId = cancelled.AppointmentId,
                        AppointmentId = cancelled.AppointmentId,
                        CustomerId = cancelled.CustomerId,
                        CustomerEmail = cancelled.CustomerEmail
                    }, cancellationToken);
                    break;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<IReadOnlyList<BookingSagaState>> IncompleteAsync(CancellationToken cancellationToken)
        => _db.Sagas.Where(item => item.Step == SagaStep.Started || item.Step == SagaStep.Reserved || item.Step == SagaStep.PendingSaved)
            .Cast<BookingSagaState>()
            .ToListAsync(cancellationToken)
            .ContinueWith(task => (IReadOnlyList<BookingSagaState>)task.Result, cancellationToken);
}

internal sealed class CustomerGateway : ICustomerGateway
{
    private readonly HttpClient _http;
    private readonly CacheAside _cache;

    public CustomerGateway(HttpClient http, CacheAside cache)
    {
        _http = http;
        _cache = cache;
    }

    public Task<CustomerView?> GetAsync(Guid id, CancellationToken cancellationToken)
        => _cache.GetOrCreateAsync($"customer:{id}:summary", async token =>
        {
            var response = await _http.GetAsync($"/api/v1/customers/{id}", token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<CustomerView>(token);
            return body;
        }, TimeSpan.FromMinutes(5), cancellationToken);
}

