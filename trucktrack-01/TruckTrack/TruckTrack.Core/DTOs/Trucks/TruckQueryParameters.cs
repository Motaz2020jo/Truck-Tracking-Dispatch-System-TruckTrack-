using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Trucks
{
    public class TruckQueryParameters : BaseQueryParameters
    {
        public TruckStatus? Status { get; set; }
        public string? RawStatus { get; set; }

    }
}