using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Alerts
{
    public class AlertResponseDto
    {
        public int AlertId { get; set; }
        public int TripId { get; set; }
        public string? TripReference { get; set; }
        public string? TruckPlateNumber { get; set; }
        public string? DriverName { get; set; }
        public AlertType Type { get; set; }
        public AlertStatus Status { get; set; }
        public string Message { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? HandledByName { get; set; }
        public string? ResolutionNote { get; set; }
    }
}