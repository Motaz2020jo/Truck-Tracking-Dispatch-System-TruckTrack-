using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Reports
{
    public class TripReportDto
    {
        public int TripId { get; set; }
        public string TripReference { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;

        public string? TruckPlateNumber { get; set; }
        public string? TruckModel { get; set; }
        public string? DriverName { get; set; }

        public DateTime PlannedStart { get; set; }
        public DateTime ExpectedArrival { get; set; }

        public DateTime? StartedAt { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public double? DistanceKm { get; set; }
        public int AlertsCount { get; set; }

        public TripStatus Status { get; set; }
    }
}
