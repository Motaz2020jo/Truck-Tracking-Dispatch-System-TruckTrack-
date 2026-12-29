using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Zones
{
    public class UpdateZoneDto
    {
        public string? Name { get; set; }
        public ZoneType? Type { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public double? RadiusMeters { get; set; }
        public int? CustomerId { get; set; }
    }
}
