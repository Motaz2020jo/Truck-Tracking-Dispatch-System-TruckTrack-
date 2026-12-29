using TruckTrack.Core.Enums;

namespace TruckTrack.Core.DTOs.Trips;

public class PodUploadHistoryDto
{
    public int Id { get; set; }
    public int AttemptNumber { get; set; }
    public string PhotoUrl { get; set; } = string.Empty;
    public string SubmittedReceiverName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }

    public PodVerificationStatus VerificationStatus { get; set; }
    public bool? IsClearImage { get; set; }
    public bool? IsDeliveryRelated { get; set; }
    public bool? HasPackageOrSlip { get; set; }
    public string? ExtractedReceiverName { get; set; }
    public string? ExtractedDate { get; set; }
    public PodMatchResult? NameMatch { get; set; }
    public PodMatchResult? DateMatch { get; set; }
    public double? Confidence { get; set; }
    public List<string> VerificationReasons { get; set; } = new();
    public DateTime? VerifiedAt { get; set; }

    public DateTime? ReuploadRequestedAt { get; set; }
    public string? ReuploadRequestNote { get; set; }
}

public class RequestPodReuploadDto
{
    public string? Note { get; set; }
}

public record PodVerificationJob(int PodUploadHistoryId);

public class PodVisionAssessment
{
    public bool IsClearImage { get; set; }
    public bool IsDeliveryRelated { get; set; }
    public bool HasPackageOrSlip { get; set; }
    public string? ExtractedReceiverName { get; set; }
    public string? ExtractedCustomerName { get; set; }
    public string? ExtractedDate { get; set; }
    public PodMatchResult NameMatch { get; set; } = PodMatchResult.NotReadable;
    public PodMatchResult CustomerMatch { get; set; } = PodMatchResult.NotReadable;
    public PodMatchResult DateMatch { get; set; } = PodMatchResult.NotReadable;
    public double Confidence { get; set; }
    public List<string> Reasons { get; set; } = new();
}

public class PodVerificationClientResult
{
    public bool Success { get; set; }
    public PodVisionAssessment? Assessment { get; set; }
    public string? FailureReason { get; set; }

    public static PodVerificationClientResult Ok(PodVisionAssessment assessment) =>
        new() { Success = true, Assessment = assessment };

    public static PodVerificationClientResult Fail(string reason) =>
        new() { Success = false, FailureReason = reason };
}