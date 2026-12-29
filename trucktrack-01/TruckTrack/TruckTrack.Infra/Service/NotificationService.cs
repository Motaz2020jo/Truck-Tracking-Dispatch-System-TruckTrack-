using Microsoft.Extensions.Logging;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Service;
using TruckTrack.Core.DTOs.Notifications;

namespace TruckTrack.Infra.Service;

public class NotificationService(
    INotificationRepository notificationRepository,
    INotificationNotifier notificationNotifier,
    IEmailService emailService,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<NotificationListResponseDto> GetUserNotificationsAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var items = await notificationRepository.GetByUserIdAsync(userId, 50, cancellationToken);
        var unreadCount = await notificationRepository.GetUnreadCountAsync(userId, cancellationToken);

        return new NotificationListResponseDto
        {
            UnreadCount = unreadCount,
            Items = items.Select(n => n.ToResponseDto()).ToList()
        };
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await notificationRepository.GetUnreadCountAsync(userId, cancellationToken);
    }

    public async Task MarkAsReadAsync(
        int notificationId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var notification = await notificationRepository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null)
            throw new NotFoundException($"Notification with ID {notificationId} was not found.");

        if (notification.UserId != userId)
            throw new ForbiddenException("You are not authorized to access this notification.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await notificationRepository.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllAsReadAsync(int userId, CancellationToken cancellationToken = default)
    {
        await notificationRepository.MarkAllAsReadAsync(userId, cancellationToken);
    }

    public async Task NotifyTripAssignedAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        if (!trip.DriverId.HasValue)
            return;

        var truckLabel = trip.Truck?.PlateNumber ?? "assigned truck";
        await CreateAndPushToUserAsync(
            userId: trip.DriverId.Value,
            title: "New Trip Assigned",
            message: $"You have been assigned to trip {trip.Reference} for {trip.CustomerName} (Truck: {truckLabel}).",
            link: "/my-trips",
            cancellationToken);
    }

    public async Task NotifyTripDispatchedAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        if (!trip.DriverId.HasValue)
            return;

        await CreateAndPushToUserAsync(
            userId: trip.DriverId.Value,
            title: "Trip Dispatched",
            message: $"Trip {trip.Reference} for {trip.CustomerName} is now Dispatched and ready to start.",
            link: "/my-trips",
            cancellationToken);
    }

    public async Task NotifyTripCancelledAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        if (!trip.DriverId.HasValue)
            return;

        var reasonText = string.IsNullOrWhiteSpace(trip.CancelReason)
            ? string.Empty
            : $" Reason: {trip.CancelReason}";

        await CreateAndPushToUserAsync(
            userId: trip.DriverId.Value,
            title: "Trip Cancelled",
            message: $"Trip {trip.Reference} for {trip.CustomerName} has been cancelled.{reasonText}",
            link: "/my-trips",
            cancellationToken);
    }

    public async Task NotifyTripStartedAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        var driverName = trip.Driver?.FullName ?? "Driver";
        await CreateAndPushToDispatchersAsync(
            title: "Trip Started",
            message: $"Trip {trip.Reference} ({trip.CustomerName}) has started by {driverName}.",
            link: $"/trips/{trip.Id}",
            cancellationToken);

        await emailService.SendTripStartedEmailAsync(
            toEmail: trip.CustomerEmail,
            customerName: trip.CustomerName,
            tripReference: trip.Reference,
            trackingToken: trip.TrackingToken,
            expectedArrivalUtc: trip.ExpectedArrival,
            cancellationToken);
    }

    public async Task NotifyTripDeliveredAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        await CreateAndPushToDispatchersAsync(
            title: "Trip Delivered",
            message: $"Trip {trip.Reference} ({trip.CustomerName}) has been delivered at all stops.",
            link: $"/trips/{trip.Id}",
            cancellationToken);

        await emailService.SendTripDeliveredEmailAsync(
            toEmail: trip.CustomerEmail,
            customerName: trip.CustomerName,
            tripReference: trip.Reference,
            trackingToken: trip.TrackingToken,
            deliveredAtUtc: trip.DeliveredAt ?? DateTime.UtcNow,
            cancellationToken);
    }

    public async Task NotifyStopArrivedAsync(
        int tripId,
        string tripReference,
        string zoneName,
        CancellationToken cancellationToken = default)
    {
        await CreateAndPushToDispatchersAsync(
            title: "Stop Arrived",
            message: $"Truck on trip {tripReference} arrived at '{zoneName}'.",
            link: $"/trips/{tripId}",
            cancellationToken);
    }

    public async Task NotifyNewAlertAsync(
        int tripId,
        string tripReference,
        string alertType,
        string alertMessage,
        CancellationToken cancellationToken = default)
    {
        await CreateAndPushToDispatchersAsync(
            title: $"New Alert ({alertType})",
            message: $"Trip {tripReference}: {alertMessage}",
            link: "/live-map",
            cancellationToken);
    }

    private async Task CreateAndPushToUserAsync(
        int userId,
        string title,
        string message,
        string? link,
        CancellationToken cancellationToken)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Link = link,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await notificationRepository.AddAsync(notification, cancellationToken);
        await notificationRepository.SaveChangesAsync(cancellationToken);

        await PushRealtimeAsync(notification, cancellationToken);
    }

    private async Task CreateAndPushToDispatchersAsync(
        string title,
        string message,
        string? link,
        CancellationToken cancellationToken)
    {
        var dispatcherIds = await notificationRepository.GetActiveDispatcherIdsAsync(cancellationToken);
        if (dispatcherIds.Count == 0)
            return;

        var now = DateTime.UtcNow;
        var notifications = dispatcherIds.Select(dispatcherId => new Notification
        {
            UserId = dispatcherId,
            Title = title,
            Message = message,
            Link = link,
            IsRead = false,
            CreatedAt = now
        }).ToList();

        await notificationRepository.AddRangeAsync(notifications, cancellationToken);
        await notificationRepository.SaveChangesAsync(cancellationToken);

        foreach (var notification in notifications)
        {
            await PushRealtimeAsync(notification, cancellationToken);
        }
    }

    private async Task PushRealtimeAsync(Notification notification, CancellationToken cancellationToken)
    {
        try
        {
            var unreadCount = await notificationRepository.GetUnreadCountAsync(notification.UserId, cancellationToken);
            await notificationNotifier.SendNotificationToUserAsync(
                notification.UserId,
                notification.ToResponseDto(),
                unreadCount,
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to push real-time notification {NotificationId} to user {UserId}.", notification.Id, notification.UserId);
        }
    }

    public async Task NotifyPodFlaggedAsync(
    Trip trip,
    TripStop stop,
    IReadOnlyCollection<string> reasons,
    CancellationToken cancellationToken = default)
    {
        var zoneLabel = stop.Zone?.Name ?? $"Stop #{stop.Sequence}";
        var firstReason = reasons
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .FirstOrDefault();

        var shortReason = string.IsNullOrWhiteSpace(firstReason)
            ? "Visual verification flagged issues for review."
            : (firstReason.Length > 180 ? firstReason[..180] + "..." : firstReason);

        var recipientIds = await notificationRepository.GetActiveAdminAndDispatcherIdsAsync(cancellationToken);

        await CreateAndPushToUsersAsync(
            userIds: recipientIds,
            title: "POD Flagged for Review",
            message: $"POD for stop '{zoneLabel}' on trip {trip.Reference} was flagged: {shortReason}",
            link: $"/trips/{trip.Id}",
            cancellationToken);
    }

    private async Task CreateAndPushToUsersAsync(
        IReadOnlyCollection<int> userIds,
        string title,
        string message,
        string? link,
        CancellationToken cancellationToken)
    {
        var distinctUserIds = userIds.Distinct().ToList();
        if (distinctUserIds.Count == 0)
            return;

        var now = DateTime.UtcNow;
        var notifications = distinctUserIds.Select(userId => new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Link = link,
            IsRead = false,
            CreatedAt = now
        }).ToList();

        await notificationRepository.AddRangeAsync(notifications, cancellationToken);
        await notificationRepository.SaveChangesAsync(cancellationToken);

        foreach (var notification in notifications)
        {
            await PushRealtimeAsync(notification, cancellationToken);
        }
    }

    public async Task NotifyPodReuploadRequestedAsync(
    Trip trip,
    TripStop stop,
    string? note,
    CancellationToken cancellationToken = default)
    {
        if (!trip.DriverId.HasValue)
            return;

        var zoneLabel = stop.Zone?.Name ?? $"Stop #{stop.Sequence}";
        var noteText = string.IsNullOrWhiteSpace(note)
            ? string.Empty
            : $" Note: {note.Trim()}";

        await CreateAndPushToUserAsync(
            userId: trip.DriverId.Value,
            title: "POD Re-upload Requested",
            message: $"Please re-upload POD for '{zoneLabel}' on trip {trip.Reference}.{noteText}",
            link: "/my-trips",
            cancellationToken);
    }
}