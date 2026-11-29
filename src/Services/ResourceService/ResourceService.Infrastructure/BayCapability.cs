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

public sealed class BayCapability
{
    public Guid Id { get; set; }
    public Guid ServiceBayId { get; set; }
    public string Code { get; set; } = string.Empty;
}

public sealed class BayWindow
{
    public Guid Id { get; set; }
    public Guid ServiceBayId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly StartLocal { get; set; }
    public TimeOnly EndLocal { get; set; }
}

