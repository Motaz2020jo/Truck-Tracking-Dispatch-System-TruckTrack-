using TruckTrack.Core.DTOs.Dashboard;
using TruckTrack.Core.Interfaces;
using TruckTrack.Core.Interfaces.Services;


namespace TruckTrack.Infra.Service;

public sealed class DashboardService(IDashboardRepository dashboardRepository) : IDashboardService
{
    // Get dashboard KPIs and 30-day on-time delivery rate
    public async Task<DashboardKpisResponseDto> GetKpisAsync(CancellationToken cancellationToken = default)
    {
        // Compute UTC boundaries for today's scheduled trips and the 30-day lookback window
        var nowUtc = DateTime.UtcNow;
        var todayStartUtc = nowUtc.Date;
        var todayEndUtc = todayStartUtc.AddDays(1);
        var thirtyDaysAgoUtc = nowUtc.AddDays(-30);

        var trucksOnRoad = await dashboardRepository.CountTrucksOnTheRoadAsync(cancellationToken);
        var tripsToday = await dashboardRepository.CountTripsPlannedForDateAsync(todayStartUtc, todayEndUtc, cancellationToken);
        var (onTimeCount, totalDeliveredCount) = await dashboardRepository.GetDeliveryStatsSinceAsync(thirtyDaysAgoUtc, cancellationToken);
        var openAlerts = await dashboardRepository.CountOpenAlertsAsync(cancellationToken);

        // Avoid division by zero when no deliveries were completed in the last 30 days
        var onTimeRate = totalDeliveredCount == 0
            ? 0.0
            : Math.Round((double)onTimeCount / totalDeliveredCount * 100, 2);

        return new DashboardKpisResponseDto(
            TrucksOnTheRoad: trucksOnRoad,
            TripsToday: tripsToday,
            OnTimeRate: onTimeRate,
            OpenAlerts: openAlerts
        );
    }

    // Build daily completed trip series (last 14 days) and alert breakdown by type (last 30 days)
    public async Task<DashboardChartsResponseDto> GetChartsAsync(CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        var todayUtc = DateOnly.FromDateTime(nowUtc);

        // Include today as the 14th day by starting 13 days earlier at UTC midnight
        var start14DaysUtc = nowUtc.Date.AddDays(-13);
        var start30DaysUtc = nowUtc.AddDays(-30);

        var deliveredTimestamps = await dashboardRepository
            .GetDeliveredTripTimestampsSinceAsync(start14DaysUtc, cancellationToken);

        var alertsByType = await dashboardRepository
            .GetAlertCountsByTypeSinceAsync(start30DaysUtc, cancellationToken);

        // Map completed trips by calendar date so missing days can be filled with zero
        var countsByDay = deliveredTimestamps
            .GroupBy(dt => DateOnly.FromDateTime(dt))
            .ToDictionary(g => g.Key, g => g.Count());

        var tripsCompletedPerDay = Enumerable.Range(0, 14)
            .Select(offset =>
            {
                var day = todayUtc.AddDays(-13 + offset);
                return new DailyCompletedTripsDto(
                    day,
                    countsByDay.GetValueOrDefault(day, 0)
                );
            })
            .ToList();

        return new DashboardChartsResponseDto
        {
            TripsCompletedPerDay = tripsCompletedPerDay,
            AlertsByType = alertsByType
        };
    }

    // Delegate driver-specific dashboard metrics to the repository layer
    public Task<DriverDashboardResponseDto> GetDriverDashboardAsync(int driverId,CancellationToken cancellationToken = default)
    {
        return dashboardRepository.GetDriverDashboardAsync(driverId, cancellationToken);
    }
}