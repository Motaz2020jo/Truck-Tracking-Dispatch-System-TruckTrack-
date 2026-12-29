using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.DTOs.Trips;

public class GetTripsQueryDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    // Search by Reference or CustomerName
    public string? Search { get; set; }

    // Filters
    public TripStatus? Status { get; set; }
    public int? CustomerId { get; set; }
    public int? DriverId { get; set; }
    public int? TruckId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    // Sorting
    public string SortBy { get; set; } = "plannedStart";
    public string SortDirection { get; set; } = "desc";
}