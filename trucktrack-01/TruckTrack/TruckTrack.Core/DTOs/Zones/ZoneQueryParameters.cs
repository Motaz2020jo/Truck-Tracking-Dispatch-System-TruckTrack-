using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Zones
{
    public class ZoneQueryParameters : BaseQueryParameters
    {
        public ZoneType? Type { get; set; }
        public int? CustomerId { get; set; }
    }
}