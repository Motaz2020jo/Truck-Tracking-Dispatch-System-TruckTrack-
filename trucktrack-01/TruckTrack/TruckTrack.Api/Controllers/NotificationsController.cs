using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckTrack.Core.DTOs.Notifications;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<NotificationListResponseDto>> GetMyNotifications(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new { statusCode = 401, message = "Invalid or missing user identifier in token." });

        var result = await notificationService.GetUserNotificationsAsync(userId.Value, cancellationToken);
        return Ok(result);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> GetUnreadCount(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new { statusCode = 401, message = "Invalid or missing user identifier in token." });

        var unreadCount = await notificationService.GetUnreadCountAsync(userId.Value, cancellationToken);
        return Ok(new { unreadCount });
    }

    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new { statusCode = 401, message = "Invalid or missing user identifier in token." });

        await notificationService.MarkAsReadAsync(id, userId.Value, cancellationToken);
        return NoContent();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized(new { statusCode = 401, message = "Invalid or missing user identifier in token." });

        await notificationService.MarkAllAsReadAsync(userId.Value, cancellationToken);
        return NoContent();
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }
}