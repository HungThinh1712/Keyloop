using DealershipService.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DealershipService.API.Controllers;

[ApiController]
[Route("api/v1/dealerships")]
public sealed class DealershipsController : ControllerBase
{
    private readonly IDealershipReader _reader;

    public DealershipsController(IDealershipReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        _reader = reader;
    }

    [HttpGet("{dealershipId:guid}/service-types/{serviceTypeId:guid}")]
    [Authorize(Policy = "InternalOrStaff")]
    public async Task<IActionResult> GetServiceType(Guid dealershipId, Guid serviceTypeId, CancellationToken cancellationToken)
    {
        var snapshot = await _reader.GetServiceTypeAsync(dealershipId, serviceTypeId, cancellationToken);
        return snapshot is null ? NotFound() : Ok(snapshot);
    }
}
