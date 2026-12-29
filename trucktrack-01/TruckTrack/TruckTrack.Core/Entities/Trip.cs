using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Entities
{
    public class Trip
    {
        public int Id { get; set; }
        public string Reference { get; set; } = string.Empty;

        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public int? TruckId { get; set; }
        public Truck? Truck { get; set; }

        public int? DriverId { get; set; }
        public User? Driver { get; set; }

        // Copied snapshot from Customer at trip creation (FR-10)
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;

        public DateTime PlannedStart { get; set; }
        public DateTime ExpectedArrival { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? CompletedAt { get; set; } // Useful to check 24h tracking link expiry (FR-23)

        public TripStatus Status { get; set; } = TripStatus.Planned;
        public string TrackingToken { get; set; } = string.Empty;
        public string? CancelReason { get; set; }

        public ICollection<TripStop> Stops { get; set; } = new List<TripStop>();
        public ICollection<LocationPing> LocationPings { get; set; } = new List<LocationPing>();
        public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    }
}
