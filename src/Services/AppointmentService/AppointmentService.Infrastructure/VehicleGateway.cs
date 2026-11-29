using System.Net.Http.Json;
using System.Text.Json;
using AppointmentService.Application;
using AppointmentService.Domain;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure;
using FluentValidation;
using IntegrationEvents;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;

namespace AppointmentService.Infrastructure;

internal sealed class VehicleGateway : IVehicleGateway
{
    private readonly HttpClient _http;
    private readonly CacheAside _cache;

    public VehicleGateway(HttpClient http, CacheAside cache)
    {
        _http = http;
        _cache = cache;
    }

    public Task<VehicleView?> GetAsync(Guid id, CancellationToken cancellationToken)
        => _cache.GetOrCreateAsync($"vehicle:{id}:summary", async token =>
        {
            var response = await _http.GetAsync($"/api/v1/vehicles/{id}", token);
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<VehicleView>(token) : null;
        }, TimeSpan.FromMinutes(5), cancellationToken);
}

