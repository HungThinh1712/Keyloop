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

public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
public sealed record BookingResponse(int StatusCode, string Body, bool Replay);

public interface ICustomerGateway
{
    Task<CustomerView?> GetAsync(Guid id, CancellationToken cancellationToken);
}

public interface IVehicleGateway
{
    Task<VehicleView?> GetAsync(Guid id, CancellationToken cancellationToken);
}

