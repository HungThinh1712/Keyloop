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

public sealed record ServiceView(int DurationMinutes, string TimeZoneId, IReadOnlyList<string> Qualifications, IReadOnlyList<string> Capabilities, IReadOnlyList<DailyWindow> Hours);
public sealed record HoldView(bool Succeeded, int StatusCode, string? Detail, Guid? ReservationId, Guid? TechnicianId, Guid? ServiceBayId);
