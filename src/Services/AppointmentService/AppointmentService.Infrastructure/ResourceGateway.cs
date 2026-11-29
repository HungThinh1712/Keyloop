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

internal sealed class ResourceGateway : IResourceGateway
{
    private readonly HttpClient _http;

    public ResourceGateway(HttpClient http)
    {
        _http = http;
    }

    public async Task<HoldView> ReserveAsync(Guid sagaId, Guid dealershipId, DateTime startUtc, DateTime endUtc, IReadOnlyCollection<string> qualifications, IReadOnlyCollection<string> capabilities, string timeZoneId, CancellationToken cancellationToken)
    {
        var response = await _http.PostAsJsonAsync("/api/v1/resources/reservations", new
        {
            SagaId = sagaId,
            DealershipId = dealershipId,
            StartTimeUtc = startUtc,
            EndTimeUtc = endUtc,
            RequiredQualifications = qualifications,
            RequiredCapabilities = capabilities,
            TimeZoneId = timeZoneId
        }, cancellationToken);
        var body = await response.Content.ReadFromJsonAsync<ReservationBody>(cancellationToken);
        return new HoldView(response.IsSuccessStatusCode && body?.Succeeded == true, (int)response.StatusCode, body?.Detail, body?.ReservationId, body?.TechnicianId, body?.ServiceBayId);
    }

    public async Task<bool> ConfirmAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        var response = await _http.PostAsync($"/api/v1/resources/reservations/{reservationId}/confirm", null, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task ReleaseAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        await _http.PostAsync($"/api/v1/resources/reservations/{reservationId}/release", null, cancellationToken);
    }

    public async Task<IReadOnlyList<SlotView>> GetAvailabilityAsync(Guid dealershipId, DateOnly date, int durationMinutes, IReadOnlyCollection<string> qualifications, IReadOnlyCollection<string> capabilities, string timeZoneId, CancellationToken cancellationToken)
    {
        var qualificationQuery = string.Join("&", qualifications.Select(code => "qualifications=" + Uri.EscapeDataString(code)));
        var capabilityQuery = string.Join("&", capabilities.Select(code => "capabilities=" + Uri.EscapeDataString(code)));
        var response = await _http.GetAsync($"/api/v1/resources/availability?dealershipId={dealershipId}&date={date:yyyy-MM-dd}&durationMinutes={durationMinutes}&timeZoneId={Uri.EscapeDataString(timeZoneId)}&{qualificationQuery}&{capabilityQuery}", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        return await response.Content.ReadFromJsonAsync<List<SlotView>>(cancellationToken) ?? [];
    }

    private sealed record ReservationBody(bool Succeeded, string? Detail, Guid? ReservationId, Guid? TechnicianId, Guid? ServiceBayId);
}

