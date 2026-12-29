namespace TruckTrack.Core.DTOs.Dashboard;

public sealed record DashboardKpisResponseDto(
    int TrucksOnTheRoad,
    int TripsToday,
    double OnTimeRate,
    int OpenAlerts
);