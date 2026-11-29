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

public sealed record CompleteAppointmentCommand(Guid AppointmentId) : IRequest<BookingResponse>;
public sealed record GetAppointmentByIdQuery(Guid Id, string CallerRole, Guid CallerId) : IRequest<AppointmentView?>;
