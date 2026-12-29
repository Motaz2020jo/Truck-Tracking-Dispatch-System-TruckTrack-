using TruckTrack.Core.DTOs.Notifications;

namespace TruckTrack.Core.Service;

public interface INotificationNotifier
{
    Task SendNotificationToUserAsync(
        int userId,
        NotificationResponseDto notification,
        int unreadCount,
        CancellationToken cancellationToken = default);
}