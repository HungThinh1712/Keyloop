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

public interface IDealershipGateway
{
    Task<ServiceView?> GetServiceTypeAsync(Guid dealershipId, Guid serviceTypeId, CancellationToken cancellationToken);
}

public interface IResourceGateway
{
    Task<HoldView> ReserveAsync(Guid sagaId, Guid dealershipId, DateTime startUtc, DateTime endUtc, IReadOnlyCollection<string> qualifications, IReadOnlyCollection<string> capabilities, string timeZoneId, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(Guid reservationId, CancellationToken cancellationToken);
    Task ReleaseAsync(Guid reservationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SlotView>> GetAvailabilityAsync(Guid dealershipId, DateOnly date, int durationMinutes, IReadOnlyCollection<string> qualifications, IReadOnlyCollection<string> capabilities, string timeZoneId, CancellationToken cancellationToken);
}

