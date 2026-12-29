using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Zones
{
    public class ZoneResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ZoneType Type { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public double RadiusMeters { get; set; }
        public int? CustomerId { get; set; }
        public string? CustomerName { get; set; }
    }
}
