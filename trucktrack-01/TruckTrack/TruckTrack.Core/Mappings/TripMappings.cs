using System.Text.Json;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings;

public static class TripMappings
{
    public static TripResponseDto ToResponseDto(
        this Trip trip,
        IReadOnlyDictionary<int, Zone>? zonesLookup = null,
        bool includePodHistory = false)
    {
        return new TripResponseDto
        {
            Id = trip.Id,
            Reference = trip.Reference,
            CustomerId = trip.CustomerId,
            CustomerName = trip.CustomerName,
            CustomerPhone = trip.CustomerPhone,
            CustomerEmail = trip.CustomerEmail,
            TruckId = trip.TruckId,
            TruckPlateNumber = trip.Truck?.PlateNumber,
            DriverId = trip.DriverId,
            DriverName = trip.Driver?.FullName,
            PlannedStart = trip.PlannedStart,
            ExpectedArrival = trip.ExpectedArrival,
            StartedAt = trip.StartedAt,
            DeliveredAt = trip.DeliveredAt,
            CompletedAt = trip.CompletedAt,
            Status = trip.Status.ToString(),
            TrackingToken = trip.TrackingToken,
            CancelReason = trip.CancelReason,
            Stops = trip.Stops
                .OrderBy(s => s.Sequence)
                .Select(s => s.ToStopResponseDto(zonesLookup, includePodHistory))
                .ToList()
        };
    }

    public static TripDetailsResponseDto ToDetailsResponseDto(
        this Trip trip,
        IReadOnlyDictionary<int, Zone>? zonesLookup = null,
        bool includePodHistory = true)
    {
        return new TripDetailsResponseDto
        {
            Id = trip.Id,
            Reference = trip.Reference,
            CustomerId = trip.CustomerId,
            CustomerName = trip.CustomerName,
            CustomerPhone = trip.CustomerPhone,
            CustomerEmail = trip.CustomerEmail,
            TruckId = trip.TruckId,
            TruckPlateNumber = trip.Truck?.PlateNumber,
            DriverId = trip.DriverId,
            DriverName = trip.Driver?.FullName,
            PlannedStart = trip.PlannedStart,
            ExpectedArrival = trip.ExpectedArrival,
            StartedAt = trip.StartedAt,
            DeliveredAt = trip.DeliveredAt,
            CompletedAt = trip.CompletedAt,
            Status = trip.Status.ToString(),
            TrackingToken = trip.TrackingToken,
            CancelReason = trip.CancelReason,
            Stops = trip.Stops
                .OrderBy(s => s.Sequence)
                .Select(s => s.ToStopResponseDto(zonesLookup, includePodHistory))
                .ToList(),
            Alerts = trip.Alerts
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new TripAlertDto
                {
                    Id = a.Id,
                    Type = a.Type.ToString(),
                    Status = a.Status.ToString(),
                    Message = a.Message,
                    CreatedAt = a.CreatedAt
                })
                .ToList(),
            RoutePoints = trip.LocationPings
                .OrderBy(p => p.RecordedAt)
                .Select(p => new TripRoutePointDto
                {
                    Latitude = p.Latitude,
                    Longitude = p.Longitude,
                    SpeedKmh = p.SpeedKmh,
                    RecordedAt = p.RecordedAt
                })
                .ToList()
        };
    }

    public static TripStopResponseDto ToStopResponseDto(
        this TripStop stop,
        IReadOnlyDictionary<int, Zone>? zonesLookup = null,
        bool includePodHistory = false)
    {
        var zone = stop.Zone
            ?? (zonesLookup is not null && zonesLookup.TryGetValue(stop.ZoneId, out var z) ? z : null);

        var orderedHistories = stop.PodUploadHistories?
            .OrderByDescending(h => h.AttemptNumber)
            .ToList() ?? new();

        var latestHistory = orderedHistories.FirstOrDefault();

        return new TripStopResponseDto
        {
            Id = stop.Id,
            ZoneId = stop.ZoneId,
            ZoneName = zone?.Name ?? string.Empty,
            ZoneType = zone?.Type.ToString() ?? string.Empty,
            Latitude = zone?.Latitude ?? 0,
            Longitude = zone?.Longitude ?? 0,
            RadiusMeters = zone?.RadiusMeters ?? 0,
            Sequence = stop.Sequence,
            ArrivedAt = stop.ArrivedAt,
            ReceiverName = stop.ReceiverName,
            PodPhotoUrl = stop.PodPhotoUrl,

            LatestPodAttemptNumber = stop.LatestPodAttemptNumber,
            PodVerificationStatus = stop.PodVerificationStatus,
            PodVerificationNotes = stop.PodVerificationNotes,
            PodVerifiedAt = stop.PodVerifiedAt,
            PodReuploadRequestedAt = stop.PodReuploadRequestedAt,
            PodReuploadRequestNote = stop.PodReuploadRequestedAt.HasValue
                ? latestHistory?.ReuploadRequestNote
                : null,
            PodHistories = includePodHistory
                ? orderedHistories.Select(h => new PodUploadHistoryDto
                {
                    Id = h.Id,
                    AttemptNumber = h.AttemptNumber,
                    PhotoUrl = h.PhotoUrl,
                    SubmittedReceiverName = h.SubmittedReceiverName,
                    UploadedAt = h.UploadedAt,
                    VerificationStatus = h.VerificationStatus,
                    IsClearImage = h.IsClearImage,
                    IsDeliveryRelated = h.IsDeliveryRelated,
                    HasPackageOrSlip = h.HasPackageOrSlip,
                    ExtractedReceiverName = h.ExtractedReceiverName,
                    ExtractedDate = h.ExtractedDate,
                    NameMatch = h.NameMatch,
                    DateMatch = h.DateMatch,
                    Confidence = h.Confidence,
                    VerificationReasons = DeserializeReasons(h.VerificationReasonsJson),
                    VerifiedAt = h.VerifiedAt,
                    ReuploadRequestedAt = h.ReuploadRequestedAt,
                    ReuploadRequestNote = h.ReuploadRequestNote
                }).ToList()
                : new()
        };
    }

    private static List<string> DeserializeReasons(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new();

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }
}