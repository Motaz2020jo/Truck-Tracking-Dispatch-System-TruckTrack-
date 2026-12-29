using TruckTrack.Core.Enums;

namespace TruckTrack.Core.Entities
{
    public class TripStop
    {
        public int Id { get; set; }
        public int TripId { get; set; }
        public Trip Trip { get; set; } = null!;

        public int ZoneId { get; set; }
        public Zone Zone { get; set; } = null!;

        public int Sequence { get; set; }
        public DateTime? ArrivedAt { get; set; }
        public string? ReceiverName { get; set; }
        public string? PodPhotoUrl { get; set; }

        public int LatestPodAttemptNumber { get; set; } = 0;
        public PodVerificationStatus? PodVerificationStatus { get; set; }
        public string? PodVerificationNotes { get; set; }
        public DateTime? PodVerifiedAt { get; set; }
        public DateTime? PodReuploadRequestedAt { get; set; }

        public ICollection<PodUploadHistory> PodUploadHistories { get; set; } = new List<PodUploadHistory>();
    }
}
