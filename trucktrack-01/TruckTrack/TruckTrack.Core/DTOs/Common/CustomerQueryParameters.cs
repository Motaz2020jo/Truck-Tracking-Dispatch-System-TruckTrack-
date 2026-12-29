using TruckTrack.Core.DTOs.Common;

namespace TruckTrack.Core.DTOs.Customers;

public class CustomerQueryParameters : BaseQueryParameters
{
    public bool? IsActive { get; set; }
}