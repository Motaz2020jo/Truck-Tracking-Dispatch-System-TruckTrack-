using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TruckTrack.Core.DTOs.LocationPings;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LocationPingsController(ILocationPingService pingService) : ControllerBase
    {

        [HttpPost]
        [Authorize(Roles = "Driver")]
        public async Task<ActionResult> ReceivePing([FromBody] CreateLocationPingDto dto, CancellationToken cancellationToken)
        {
            var driverClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if(driverClaim is null)
            {
                return Unauthorized();
            }
            int driverId = Convert.ToInt32(driverClaim.Value);
            await pingService.ReceivePingAsync(driverId, dto, cancellationToken);
            return Ok();
        }
    }
}
