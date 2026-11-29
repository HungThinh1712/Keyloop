using BuildingBlocks.Domain;
using BuildingBlocks.Observability;
using IntegrationEvents;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using ResourceService.Application;
using ResourceService.Domain;

namespace ResourceService.Infrastructure;

public sealed class TechnicianWindow
{
    public Guid Id { get; set; }
    public Guid TechnicianId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly StartLocal { get; set; }
    public TimeOnly EndLocal { get; set; }
}

public sealed class ServiceBayRecord
{
    public Guid Id { get; set; }
    public Guid DealershipId { get; set; }
    public string Name { get; set; } = string.Empty;
}

