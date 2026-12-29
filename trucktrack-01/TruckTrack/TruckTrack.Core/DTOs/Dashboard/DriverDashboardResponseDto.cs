namespace TruckTrack.Core.DTOs.Dashboard;

public class DriverDashboardResponseDto
{
    public int TripsThisMonth { get; set; }
    public double OnTimeRate { get; set; }
    public int AlertsCount { get; set; }
}