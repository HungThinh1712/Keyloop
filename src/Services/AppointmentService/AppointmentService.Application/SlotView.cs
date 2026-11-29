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

public sealed record SlotView(DateTime StartTimeUtc, DateTime EndTimeUtc);
public sealed record AppointmentView(Guid Id, Guid CustomerId, Guid VehicleId, Guid DealershipId, Guid ServiceTypeId, Guid? TechnicianId, Guid? ServiceBayId, Guid? ResourceReservationId, DateTime StartTimeUtc, DateTime EndTimeUtc, string Status);
