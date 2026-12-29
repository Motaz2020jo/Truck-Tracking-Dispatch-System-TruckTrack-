using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Trips
{
    public class TripRoutePointDto
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double SpeedKmh { get; set; }
        public DateTime RecordedAt { get; set; }
    }
}
