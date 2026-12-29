using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Customers;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Dispatcher")]
public class CustomersController(ICustomerService customerService, IAuditLogService auditLogService) : ControllerBase
{
    // Retrieve a filtered, sorted, and paginated list of customers
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<CustomerResponseDto>>> GetAll([FromQuery] CustomerQueryParameters query,CancellationToken cancellationToken)
    {
        var result = await customerService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    // Retrieve a single customer by its numeric ID
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var customer = await customerService.GetByIdAsync(id, cancellationToken);
        return Ok(customer);
    }

    // Create a new customer from the JSON request body
    [HttpPost]
    public async Task<ActionResult<CustomerResponseDto>> Create( [FromBody] CreateCustomerDto dto, CancellationToken cancellationToken)
    {
        var created = await customerService.CreateAsync(dto, cancellationToken);
        await auditLogService.RecordAsync(GetUserId(), "CustomerCreated", "Customer", created.Id, created.Name, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // Update an existing customer from the JSON request body
    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerResponseDto>> Update(int id, [FromBody] UpdateCustomerDto dto, CancellationToken cancellationToken)
    {
        var updated = await customerService.UpdateAsync(id, dto, cancellationToken);
        await auditLogService.RecordAsync(GetUserId(), "CustomerUpdated", "Customer", id, updated.Name, cancellationToken);
        return Ok(updated);
    }

    // Delete a customer by ID and return 204 No Content on success
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await customerService.DeleteAsync(id, cancellationToken);
        await auditLogService.RecordAsync(GetUserId(), "CustomerDeleted", "Customer", id, null, cancellationToken);
        return NoContent();
    }
    private int GetUserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}