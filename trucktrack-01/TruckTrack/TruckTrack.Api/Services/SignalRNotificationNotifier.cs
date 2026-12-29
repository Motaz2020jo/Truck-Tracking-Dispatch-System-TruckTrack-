using Microsoft.AspNetCore.SignalR;
using TruckTrack.Api.Hubs;
using TruckTrack.Core.DTOs.Notifications;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Services;

public class SignalRNotificationNotifier(IHubContext<NotificationHub> hubContext) : INotificationNotifier
{
    public async Task SendNotificationToUserAsync(
        int userId,
        NotificationResponseDto notification,
        int unreadCount,
        CancellationToken cancellationToken = default)
    {
        await hubContext.Clients
            .User(userId.ToString())
            .SendAsync("NotificationReceived", new { notification, unreadCount }, cancellationToken);
    }
}