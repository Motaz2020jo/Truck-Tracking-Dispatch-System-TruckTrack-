namespace TruckTrack.Core.DTOs.Trips;

public class TripDetailsResponseDto : TripResponseDto
{
    public List<TripAlertDto> Alerts { get; set; } = new();
    public List<TripRoutePointDto> RoutePoints { get; set; } = new();
}