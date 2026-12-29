namespace TruckTrack.Core.DTOs.Trips;

public class PublicTripTrackingDto
{
    public string Reference { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ExpectedArrival { get; set; }
    public PublicTruckPositionDto? LastPosition { get; set; }
    public List<PublicTripStopDto> Stops { get; set; } = new();
}

public class PublicTruckPositionDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime RecordedAt { get; set; }
}

public class PublicTripStopDto
{
    public int Sequence { get; set; }
    public string ZoneName { get; set; } = string.Empty;
    public string ZoneType { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime? ArrivedAt { get; set; }
}