namespace TruckTrack.Core.DTOs.Trips
{
    public class TripResponseDto
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;

        public int? TruckId { get; set; }
        public string? TruckPlateNumber { get; set; }
        public int? DriverId { get; set; }
        public string? DriverName { get; set; }

        public DateTime PlannedStart { get; set; }
        public DateTime ExpectedArrival { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public string Status { get; set; } = string.Empty;
        public string TrackingToken { get; set; } = string.Empty;
        public string? CancelReason { get; set; }

        public List<TripStopResponseDto> Stops { get; set; } = new();
        public List<TripAlertDto> Alerts { get; set; } = new();
        public List<TripRoutePointDto> RoutePoints { get; set; } = new();
    }
}
