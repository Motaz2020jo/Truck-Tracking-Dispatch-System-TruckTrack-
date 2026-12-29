
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Trucks
{
    public class TruckResponseDto
    {
        public int Id { get; set; }
        public string PlateNumber { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public double CapacityTons { get; set; }
        public TruckStatus Status { get; set; }  
        public string? PhotoUrl { get; set; }



    
    }
}
