using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TruckTrack.Core.DTOs.Dashboard;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Interfaces.Services;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    // Get dashboard KPIs for Admin and Dispatcher roles
    [HttpGet("kpis")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<DashboardKpisResponseDto>> GetKpis(CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetKpisAsync(cancellationToken);
        return Ok(result);
    }

    // Get dashboard charts for Admin and Dispatcher roles
    [HttpGet("charts")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<ActionResult<DashboardChartsResponseDto>> GetCharts(CancellationToken cancellationToken)
    {
        var charts = await dashboardService.GetChartsAsync(cancellationToken);
        return Ok(charts);
    }

    // Get dashboard metrics for the authenticated driver
    [HttpGet("driver")]
    [Authorize(Roles = "Driver")]
    public async Task<ActionResult<DriverDashboardResponseDto>> GetDriverDashboard( CancellationToken cancellationToken)
    {
        // Extract and parse driver ID from standard token claims
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdClaim, out var driverId))
        {
            throw new UnauthorizedException("Invalid or missing user identifier in token.");
        }

        var result = await dashboardService.GetDriverDashboardAsync(driverId, cancellationToken);
        return Ok(result);
    }
}