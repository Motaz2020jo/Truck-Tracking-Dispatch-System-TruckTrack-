using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public class TrucksController(ITruckService truckService) : ControllerBase
    {
        // Retrieve a filtered, sorted, and paginated list of trucks
        [HttpGet]
        public async Task<IActionResult> GetAllTrucks([FromQuery] TruckQueryParameters query,CancellationToken cancellationToken)
        {
            // Capture raw query value so the service can validate invalid enum strings explicitly
            query.RawStatus = HttpContext.Request.Query["status"].ToString();

            var result = await truckService.GetAllTrucks(query, cancellationToken);
            return Ok(result);
        }

        // Retrieve a single truck by its numeric ID
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TruckResponseDto>> GetById(int id, CancellationToken cancellationToken)
        {
            var truck = await truckService.GetTruckById(id, cancellationToken);
            return Ok(truck);
        }

        // Create a new truck with multipart form data (including optional photo upload)
        [HttpPost]
        public async Task<ActionResult<TruckResponseDto>> Create([FromForm] CreateTruckDto dto,CancellationToken cancellationToken)
        {
            var created = await truckService.CreateTruck(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // Update an existing truck using multipart form data
        [HttpPut("{id:int}")]
        public async Task<ActionResult<TruckResponseDto>> Update(
            int id,
            [FromForm] UpdateTruckDto dto,
            CancellationToken cancellationToken)
        {
            var updated = await truckService.UpdateTruck(id, dto, cancellationToken);
            return Ok(updated);
        }

        // Delete a truck by ID and return 204 No Content on success
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id,CancellationToken cancellationToken)
        {
            var deleted = await truckService.DeleteTruck(id, cancellationToken);
            return NoContent();
        }
    }
}