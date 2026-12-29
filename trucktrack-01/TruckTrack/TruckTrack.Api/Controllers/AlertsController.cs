using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Service;
using System.IdentityModel.Tokens.Jwt;

namespace TruckTrack.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Dispatcher")]
    public class AlertsController(IAlertService alertService, IAuditLogService auditLogService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<AlertResponseDto>>> GetAlerts(
            [FromQuery] AlertStatus? status,
            [FromQuery] int? tripId,
            CancellationToken cancellationToken)
        {
            var alerts = await alertService.GetAlertsAsync(status, tripId, cancellationToken);
            return Ok(alerts);
        }

        [HttpPatch("{id:int}/acknowledge")]
        public async Task<ActionResult> AcknowledgeAlert(int id, CancellationToken cancellationToken)
        {
            var dispatcherClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (dispatcherClaim is null || !int.TryParse(dispatcherClaim.Value, out int dispatcherId))
            {
                return Unauthorized(new { message = "Invalid or missing user identifier in token." });
            }

            await alertService.AcknowledgeAlertAsync(id, dispatcherId, cancellationToken);
            return Ok(new { message = "Alert acknowledged successfully." });
        }

        [HttpPatch("{id:int}/resolve")]
        public async Task<ActionResult> ResolveAlert(int id, [FromBody] ResolveAlertRequestDto dto, CancellationToken cancellationToken)
        {
            await alertService.ResolveAlertAsync(id, dto, cancellationToken);
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (int.TryParse(userIdValue, out var userId)) await auditLogService.RecordAsync(userId, "AlertResolved", "Alert", id, dto.Note, cancellationToken);
            return Ok(new { message = "Alert resolved successfully." });
        }
    }
}