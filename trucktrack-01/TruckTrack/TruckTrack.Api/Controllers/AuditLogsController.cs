using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TruckTrack.Core.DTOs.AuditLogs;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AuditLogsController(IAuditLogService auditLogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AuditLogResponseDto>>> Get(
        [FromQuery] AuditLogQueryDto query, CancellationToken cancellationToken)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue && query.FromDate > query.ToDate)
            return BadRequest(new { message = "FromDate must be earlier than or equal to ToDate." });
        var result = await auditLogService.GetAsync(query, cancellationToken);
        return Ok(result);
    }
}
