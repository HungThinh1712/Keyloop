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

public sealed record GetAppointmentsQuery(int Page, int PageSize) : IRequest<PageResult<AppointmentView>>;
public sealed record GetCustomerAppointmentsQuery(Guid CustomerId, int Page, int PageSize, string CallerRole, Guid CallerId) : IRequest<PageResult<AppointmentView>>;
