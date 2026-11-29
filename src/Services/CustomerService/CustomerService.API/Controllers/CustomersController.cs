using CustomerService.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerService.API.Controllers;

[ApiController]
[Route("api/v1/customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerReader _reader;
    private readonly ICustomerWriter _writer;

    public CustomersController(ICustomerReader reader, ICustomerWriter writer)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(writer);
        _reader = reader;
        _writer = writer;
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "BookingReader")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (User.IsInRole("CUSTOMER") && User.FindFirst("sub")?.Value != id.ToString())
        {
            return Forbid();
        }

        var customer = await _reader.GetAsync(id, cancellationToken);
        return customer is null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    [Authorize(Policy = "CatalogWriter")]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var created = await _writer.CreateAsync(request.Id, request.FullName, request.Email, request.Phone, cancellationToken);
        return Created($"/api/v1/customers/{created.Id}", created);
    }
}

public sealed record CreateCustomerRequest(Guid Id, string FullName, string Email, string Phone);
