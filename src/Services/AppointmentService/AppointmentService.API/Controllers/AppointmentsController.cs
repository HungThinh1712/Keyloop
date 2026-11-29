using System.Security.Claims;
using AppointmentService.Application;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppointmentService.API.Controllers;

[ApiController]
[Route("api/v1/appointments")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public AppointmentsController(IMediator mediator)
    {
        ArgumentNullException.ThrowIfNull(mediator);
        _mediator = mediator;
    }

    [HttpPost]
    [Authorize(Roles = "CUSTOMER,SERVICE_ADVISOR,ADMIN")]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentBody body, CancellationToken cancellationToken)
    {
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var key) || string.IsNullOrWhiteSpace(key))
        {
            return BadRequest(new ProblemDetails { Title = "Idempotency-Key is required.", Status = 400 });
        }

        var result = await _mediator.Send(new CreateAppointmentCommand(body.CustomerId, body.VehicleId, body.DealershipId, body.ServiceTypeId, body.StartTimeUtc, key.ToString(), Role(), CallerId()), cancellationToken);
        return ToAction(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "BookingReader")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var appointment = await _mediator.Send(new GetAppointmentByIdQuery(id, Role(), CallerId()), cancellationToken);
        return appointment is null ? NotFound() : Ok(appointment);
    }

    [HttpGet]
    [Authorize(Roles = "SERVICE_ADVISOR,ADMIN")]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _mediator.Send(new GetAppointmentsQuery(page, pageSize), cancellationToken));

    [HttpGet("customer/{customerId:guid}")]
    [Authorize(Policy = "BookingReader")]
    public async Task<IActionResult> ByCustomer(Guid customerId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _mediator.Send(new GetCustomerAppointmentsQuery(customerId, page, pageSize, Role(), CallerId()), cancellationToken));

    [HttpGet("dealership/{dealershipId:guid}")]
    [Authorize(Roles = "SERVICE_ADVISOR,ADMIN")]
    public async Task<IActionResult> ByDealership(Guid dealershipId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await _mediator.Send(new GetDealershipAppointmentsQuery(dealershipId, page, pageSize), cancellationToken));

    [HttpGet("availability")]
    [Authorize(Policy = "BookingReader")]
    public async Task<IActionResult> Availability([FromQuery] Guid dealershipId, [FromQuery] Guid serviceTypeId, [FromQuery] DateOnly date, CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetAvailableSlotsQuery(dealershipId, serviceTypeId, date), cancellationToken));

    [HttpPatch("{id:guid}/cancel")]
    [Authorize(Roles = "CUSTOMER,SERVICE_ADVISOR,ADMIN")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
        => ToAction(await _mediator.Send(new CancelAppointmentCommand(id, Role(), CallerId()), cancellationToken));

    [HttpPatch("{id:guid}/complete")]
    [Authorize(Roles = "SERVICE_ADVISOR,ADMIN")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
        => ToAction(await _mediator.Send(new CompleteAppointmentCommand(id), cancellationToken));

    private string Role() => User.FindFirstValue("role") ?? string.Empty;

    private Guid CallerId() => Guid.TryParse(User.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    private ContentResult ToAction(BookingResponse result)
    {
        Response.StatusCode = result.StatusCode;
        if (result.Replay)
        {
            Response.Headers["Idempotent-Replay"] = "true";
        }

        var json = result.Body.StartsWith('{') || result.Body.StartsWith('[');
        var payload = json
            ? result.Body
            : System.Text.Json.JsonSerializer.Serialize(new ProblemDetails { Status = result.StatusCode, Title = "Request rejected", Detail = result.Body });
        return Content(payload, "application/json");
    }
}

public sealed record CreateAppointmentBody(Guid CustomerId, Guid VehicleId, Guid DealershipId, Guid ServiceTypeId, DateTime StartTimeUtc);
