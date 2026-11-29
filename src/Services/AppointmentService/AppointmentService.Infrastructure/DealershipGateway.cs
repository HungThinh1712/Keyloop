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

internal sealed class DealershipGateway : IDealershipGateway
{
    private readonly HttpClient _http;

    public DealershipGateway(HttpClient http)
    {
        _http = http;
    }

    public async Task<ServiceView?> GetServiceTypeAsync(Guid dealershipId, Guid serviceTypeId, CancellationToken cancellationToken)
    {
        var response = await _http.GetAsync($"/api/v1/dealerships/{dealershipId}/service-types/{serviceTypeId}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ServiceTypeBody>(cancellationToken);
        if (body is null)
        {
            return null;
        }

        return new ServiceView(body.DurationMinutes, body.TimeZoneId, body.RequiredQualifications, body.RequiredCapabilities, body.Hours);
    }

    private sealed record ServiceTypeBody(int DurationMinutes, string TimeZoneId, string[] RequiredQualifications, string[] RequiredCapabilities, DailyWindow[] Hours);
}

