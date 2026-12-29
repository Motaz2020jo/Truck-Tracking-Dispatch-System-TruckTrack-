using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Entities
{
    public class Alert
    {
        public int Id { get; set; }
        public int TripId { get; set; }
        public Trip Trip { get; set; } = null!;

        public AlertType Type { get; set; }
        public string Message { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public AlertStatus Status { get; set; } = AlertStatus.Open;
        public DateTime CreatedAt { get; set; }

        public int? HandledById { get; set; }
        public User? HandledBy { get; set; }
        public string? ResolutionNote { get; set; }
    }
}
