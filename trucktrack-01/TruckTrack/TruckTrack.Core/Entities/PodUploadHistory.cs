using TruckTrack.Core.Enums;

namespace TruckTrack.Core.Entities;

public class PodUploadHistory
{
    public int Id { get; set; }
    public int TripStopId { get; set; }
    public TripStop TripStop { get; set; } = null!;

    public int AttemptNumber { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string SubmittedReceiverName { get; set; } = string.Empty;
    public int UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // results of the verification AI process
    public PodVerificationStatus VerificationStatus { get; set; } = PodVerificationStatus.Pending;
    public bool? IsClearImage { get; set; }
    public bool? IsDeliveryRelated { get; set; }
    public bool? HasPackageOrSlip { get; set; }
    public string? ExtractedReceiverName { get; set; }
    public string? ExtractedDate { get; set; }
    public PodMatchResult? NameMatch { get; set; }
    public PodMatchResult? DateMatch { get; set; }
    public double? Confidence { get; set; }
    public string? VerificationReasonsJson { get; set; }
    public DateTime? VerifiedAt { get; set; }

    // request for manual re-upload by admin or dispatcher
    public DateTime? ReuploadRequestedAt { get; set; }
    public int? ReuploadRequestedByUserId { get; set; }
    public string? ReuploadRequestNote { get; set; }
}