using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.LocationPings
{
    public class CreateLocationPingDto
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double SpeedKmh { get; set; }
    }
}
