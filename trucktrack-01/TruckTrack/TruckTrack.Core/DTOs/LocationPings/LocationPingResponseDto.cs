namespace TruckTrack.Core.DTOs.LocationPings
{
    public class LocationPingResponseDto
    {
        public int TripId { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double SpeedKmh { get; set; }
        public DateTime RecordedAt { get; set; }
    }
}
