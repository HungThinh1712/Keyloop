using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VehicleService.Application;

namespace VehicleService.API.Controllers;

[ApiController]
[Route("api/v1/vehicles")]
public sealed class VehiclesController : ControllerBase
{
    private readonly IVehicleReader _reader;
    private readonly IVehicleWriter _writer;

    public VehiclesController(IVehicleReader reader, IVehicleWriter writer)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(writer);
        _reader = reader;
        _writer = writer;
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var vehicle = await _reader.GetAsync(id, cancellationToken);
        return vehicle is null ? NotFound() : Ok(vehicle);
    }

    [HttpPost]
    [Authorize(Policy = "CatalogWriter")]
    public async Task<IActionResult> Register([FromBody] RegisterVehicleRequest request, CancellationToken cancellationToken)
    {
        var created = await _writer.RegisterAsync(request.Id, request.Vin, request.OwnerCustomerId, request.Make, request.Model, request.Year, cancellationToken);
        return Created($"/api/v1/vehicles/{created.Id}", created);
    }
}

public sealed record RegisterVehicleRequest(Guid Id, string Vin, Guid OwnerCustomerId, string Make, string Model, int Year);
