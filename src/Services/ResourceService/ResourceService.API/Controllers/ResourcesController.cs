using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResourceService.Application;

namespace ResourceService.API.Controllers;

[ApiController]
[Route("api/v1/resources")]
public sealed class ResourcesController : ControllerBase
{
    private readonly IResourceReservationService _reservations;

    public ResourcesController(IResourceReservationService reservations)
    {
        ArgumentNullException.ThrowIfNull(reservations);
        _reservations = reservations;
    }

    [HttpGet("availability")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> Availability([FromQuery] Guid dealershipId, [FromQuery] DateOnly date, [FromQuery] int durationMinutes, [FromQuery] string timeZoneId, [FromQuery] string[] qualifications, [FromQuery] string[] capabilities, CancellationToken cancellationToken)
    {
        var slots = await _reservations.GetAvailabilityAsync(dealershipId, date, durationMinutes, qualifications ?? [], capabilities ?? [], timeZoneId, cancellationToken);
        return Ok(slots);
    }

    [HttpPost("reservations")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> Reserve([FromBody] ReserveResourceCommand command, CancellationToken cancellationToken)
    {
        var result = await _reservations.ReserveAsync(command, cancellationToken);
        return StatusCode(result.Succeeded ? StatusCodes.Status201Created : result.StatusCode, result);
    }

    [HttpGet("reservations/{id:guid}")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await _reservations.GetAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("reservations/{id:guid}/confirm")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken)
    {
        var result = await _reservations.ConfirmAsync(id, cancellationToken);
        return result.Succeeded ? NoContent() : StatusCode(result.StatusCode, result);
    }

    [HttpPost("reservations/{id:guid}/release")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> Release(Guid id, CancellationToken cancellationToken)
    {
        var result = await _reservations.ReleaseAsync(id, cancellationToken);
        return result.Succeeded ? NoContent() : StatusCode(result.StatusCode, result);
    }
}
