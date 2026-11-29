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

public sealed record CreateAppointmentCommand(Guid CustomerId, Guid VehicleId, Guid DealershipId, Guid ServiceTypeId, DateTime StartTimeUtc, string IdempotencyKey, string CallerRole, Guid CallerId) : IRequest<BookingResponse>;
public sealed record CancelAppointmentCommand(Guid AppointmentId, string CallerRole, Guid CallerId) : IRequest<BookingResponse>;
