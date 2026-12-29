using System;
using System.Collections.Generic;
using System.Text;

namespace TruckTrack.Core.DTOs.Trips
{
    public class TripAlertDto
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Message { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}