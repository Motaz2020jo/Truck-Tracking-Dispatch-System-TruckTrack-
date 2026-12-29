using TruckTrack.Core.DTOs.Notifications;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Service;

public interface INotificationService
{
    Task<NotificationListResponseDto> GetUserNotificationsAsync(int userId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int notificationId, int userId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(int userId, CancellationToken cancellationToken = default);

    // Trip & Alert Event Handlers 
    Task NotifyTripAssignedAsync(Trip trip, CancellationToken cancellationToken = default);
    Task NotifyTripDispatchedAsync(Trip trip, CancellationToken cancellationToken = default);
    Task NotifyTripCancelledAsync(Trip trip, CancellationToken cancellationToken = default);
    Task NotifyTripStartedAsync(Trip trip, CancellationToken cancellationToken = default);
    Task NotifyTripDeliveredAsync(Trip trip, CancellationToken cancellationToken = default);

    //LocationPingService
    Task NotifyStopArrivedAsync(int tripId, string tripReference, string zoneName, CancellationToken cancellationToken = default);
    Task NotifyNewAlertAsync(int tripId, string tripReference, string alertType, string alertMessage, CancellationToken cancellationToken = default);
    // POD Verification
    Task NotifyPodFlaggedAsync(
        Trip trip,
        TripStop stop,
        IReadOnlyCollection<string> reasons,
        CancellationToken cancellationToken = default);
    Task NotifyPodReuploadRequestedAsync(
    Trip trip,
    TripStop stop,
    string? note,
    CancellationToken cancellationToken = default);
}