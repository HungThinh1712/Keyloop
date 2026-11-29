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

public sealed class VehicleOwnershipPrecheck : IBookingPrecheck
{
    private readonly IVehicleGateway _vehicles;

    public VehicleOwnershipPrecheck(IVehicleGateway vehicles)
    {
        ArgumentNullException.ThrowIfNull(vehicles);
        _vehicles = vehicles;
    }

    public async Task<string?> RejectAsync(CreateAppointmentCommand command, BookingContext context, CancellationToken cancellationToken)
    {
        context.Vehicle = await _vehicles.GetAsync(command.VehicleId, cancellationToken);
        if (context.Vehicle is null)
        {
            return "Vehicle was not found.";
        }

        return context.Vehicle.OwnerCustomerId == command.CustomerId ? null : "The vehicle is not owned by the customer.";
    }
}

public sealed class ServiceConfigurationPrecheck : IBookingPrecheck
{
    private readonly IDealershipGateway _dealerships;

    public ServiceConfigurationPrecheck(IDealershipGateway dealerships)
    {
        ArgumentNullException.ThrowIfNull(dealerships);
        _dealerships = dealerships;
    }

    public async Task<string?> RejectAsync(CreateAppointmentCommand command, BookingContext context, CancellationToken cancellationToken)
    {
        context.Service = await _dealerships.GetServiceTypeAsync(command.DealershipId, command.ServiceTypeId, cancellationToken);
        return context.Service is null ? "Dealership service type was not found." : null;
    }
}

