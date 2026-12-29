using TruckTrack.Core.DTOs.Notifications;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings;

public static class NotificationMappings
{
    public static NotificationResponseDto ToResponseDto(this Notification notification)
    {
        var utcCreatedAt = DateTime.SpecifyKind(notification.CreatedAt, DateTimeKind.Utc);

        return new NotificationResponseDto
        {
            Id = notification.Id,
            Title = notification.Title,
            Message = notification.Message,
            Link = notification.Link,
            IsRead = notification.IsRead,
            CreatedAt = utcCreatedAt
        };
    }
}