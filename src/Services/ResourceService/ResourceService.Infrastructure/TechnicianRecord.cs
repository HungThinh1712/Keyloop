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

public sealed class TechnicianRecord
{
    public Guid Id { get; set; }
    public Guid DealershipId { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class TechnicianQualification
{
    public Guid Id { get; set; }
    public Guid TechnicianId { get; set; }
    public string Code { get; set; } = string.Empty;
}

