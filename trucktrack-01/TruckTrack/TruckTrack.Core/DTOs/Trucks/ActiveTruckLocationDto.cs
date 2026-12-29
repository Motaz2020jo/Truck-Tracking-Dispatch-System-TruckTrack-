using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Trucks
{
    public class ActiveTruckLocationDto
    {
        public int TripId { get; set; }
        public int TruckId { get; set; }
        public string TruckPlateNumber { get; set; } = string.Empty;
        public int DriverId { get; set; }
        public string DriverName { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double SpeedKmh { get; set; }
        public DateTime LastUpdateTime { get; set; }
    }
}
