using TruckTrack.Core.Enums;

namespace TruckTrack.Core.DTOs.Trips;

public class TripStopResponseDto
{
    public int Id { get; set; }
    public int ZoneId { get; set; }
    public string ZoneName { get; set; } = string.Empty;
    public string ZoneType { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double RadiusMeters { get; set; }
    public int Sequence { get; set; }
    public DateTime? ArrivedAt { get; set; }
    public string? ReceiverName { get; set; }
    public string? PodPhotoUrl { get; set; }

    public int LatestPodAttemptNumber { get; set; }
    public PodVerificationStatus? PodVerificationStatus { get; set; }
    public string? PodVerificationNotes { get; set; }
    public DateTime? PodVerifiedAt { get; set; }
    public DateTime? PodReuploadRequestedAt { get; set; }
    public string? PodReuploadRequestNote { get; set; }
    public List<PodUploadHistoryDto> PodHistories { get; set; } = new();
}