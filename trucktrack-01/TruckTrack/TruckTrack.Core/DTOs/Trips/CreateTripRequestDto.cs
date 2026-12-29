namespace TruckTrack.Core.DTOs.Trips;

public class CreateTripRequestDto
{
    public string Reference { get; set; } = string.Empty;
    public int CustomerId { get; set; }

    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? CustomerEmail { get; set; }

    public DateTime PlannedStart { get; set; }
    public DateTime ExpectedArrival { get; set; }

    public List<TripStopRequestDto> Stops { get; set; } = new();
}