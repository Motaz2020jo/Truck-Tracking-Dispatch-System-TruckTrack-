using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public class ZonesController(IZoneService zoneService, IAuditLogService auditLogService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetAllZones([FromQuery] ZoneQueryParameters query)
        {
            if (HttpContext.Request.Query.TryGetValue("type", out var rawType) &&
            !string.IsNullOrWhiteSpace(rawType) &&
            !Enum.TryParse<ZoneType>(rawType.ToString(), ignoreCase: true, out _))
                {
                throw new BadRequestException($"Invalid zone type filter value: '{rawType}'.");
            }
            var result = await zoneService.GetAllZones(query);
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ZoneResponseDto>> GetById(int id)
        {
            var zone = await zoneService.GetZoneById(id);
            return Ok(zone);
        }

        [HttpPost]
        public async Task<ActionResult<ZoneResponseDto>> Create([FromBody] CreateZoneDto dto)
        {
            var created = await zoneService.CreateZone(dto);
            await auditLogService.RecordAsync(GetUserId(), "ZoneCreated", "Zone", created.Id, created.Name, CancellationToken.None);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ZoneResponseDto>> Update(int id, [FromBody] UpdateZoneDto dto, CancellationToken ct)
        {
            var updated = await zoneService.UpdateZone(id, dto);
            await auditLogService.RecordAsync(GetUserId(), "ZoneUpdated", "Zone", id, updated.Name, ct);
            return Ok(updated);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await zoneService.DeleteZone(id);
            await auditLogService.RecordAsync(GetUserId(), "ZoneDeleted", "Zone", id, null, CancellationToken.None);
            return NoContent();
        }
        private int GetUserId() => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}