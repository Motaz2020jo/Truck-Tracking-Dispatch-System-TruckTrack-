using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.DTOs.Dashboard;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Interfaces;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repositories;

public sealed class DashboardRepository(AppDbContext db) : IDashboardRepository
{
    // Count distinct trucks currently assigned to an in-transit trip
    public async Task<int> CountTrucksOnTheRoadAsync(CancellationToken cancellationToken = default)
    {
        return await db.Trips
            .AsNoTracking()
            .Where(t => t.Status == TripStatus.InTransit && t.TruckId != null)
            .Select(t => t.TruckId!.Value)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    // Count trips with a planned start inside the specified UTC window
    public async Task<int> CountTripsPlannedForDateAsync( DateTime startUtc,DateTime endUtc,CancellationToken cancellationToken = default)
    {
        return await db.Trips
            .AsNoTracking()
            .CountAsync(t => t.PlannedStart >= startUtc && t.PlannedStart < endUtc, cancellationToken);
    }

    // Compute on-time and total delivered trip counts since the given UTC timestamp
    public async Task<(int OnTimeCount, int TotalDeliveredCount)> GetDeliveryStatsSinceAsync(DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        // Project only arrival fields from delivered trips to reduce memory overhead
        var deliveredTrips = await db.Trips
            .AsNoTracking()
            .Where(t => t.DeliveredAt != null && t.DeliveredAt >= fromUtc)
            .Select(t => new { t.DeliveredAt, t.ExpectedArrival })
            .ToListAsync(cancellationToken);

        var totalDelivered = deliveredTrips.Count;
        var onTimeCount = deliveredTrips.Count(t => t.DeliveredAt!.Value <= t.ExpectedArrival);

        return (onTimeCount, totalDelivered);
    }

    // Count alerts currently in Open status
    public async Task<int> CountOpenAlertsAsync(CancellationToken cancellationToken = default)
    {
        return await db.Alerts
            .AsNoTracking()
            .CountAsync(a => a.Status == AlertStatus.Open, cancellationToken);
    }

    // Retrieve delivery timestamps since the given UTC date for daily completion charts
    public async Task<IReadOnlyList<DateTime>> GetDeliveredTripTimestampsSinceAsync(DateTime fromUtc,CancellationToken cancellationToken = default)
    {
        return await db.Trips
            .AsNoTracking()
            .Where(t => t.DeliveredAt != null && t.DeliveredAt >= fromUtc)
            .Select(t => t.DeliveredAt!.Value)
            .ToListAsync(cancellationToken);
    }

    // Group recent alerts by type and return counts ordered from highest to lowest
    public async Task<IReadOnlyList<AlertCountByTypeDto>> GetAlertCountsByTypeSinceAsync(DateTime fromUtc, CancellationToken cancellationToken = default)
    {
        // Materialize enum values first so grouping and string formatting run cleanly in memory
        var alertTypes = await db.Alerts
            .AsNoTracking()
            .Where(a => a.CreatedAt >= fromUtc)
            .Select(a => a.Type)
            .ToListAsync(cancellationToken);

        return alertTypes
            .GroupBy(type => type)
            .Select(g => new AlertCountByTypeDto(
                g.Key.ToString(),
                g.Count()
            ))
            .OrderByDescending(x => x.Count)
            .ToList();
    }

    // Build monthly trip count, on-time delivery rate, and alert count for a specific driver
    public async Task<DriverDashboardResponseDto> GetDriverDashboardAsync(int driverId,CancellationToken cancellationToken = default)
    {
        // Define current calendar month boundaries in UTC
        var nowUtc = DateTime.UtcNow;
        var monthStartUtc = new DateTime(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStartUtc = monthStartUtc.AddMonths(1);

        var tripsThisMonth = await db.Trips
            .AsNoTracking()
            .CountAsync(t => t.DriverId == driverId
            && t.PlannedStart >= monthStartUtc
            && t.PlannedStart < nextMonthStartUtc,
            cancellationToken);

        // Fetch all delivered trips for this driver to calculate historical on-time percentage
        var deliveredTrips = await db.Trips
            .AsNoTracking()
            .Where(t => t.DriverId == driverId && t.DeliveredAt != null)
            .Select(t => new
            {
                DeliveredAt = t.DeliveredAt!.Value,
                t.ExpectedArrival
            })
            .ToListAsync(cancellationToken);

        double onTimeRate = 0;
        if (deliveredTrips.Count > 0)
        {
            var onTimeCount = deliveredTrips.Count(t => t.DeliveredAt <= t.ExpectedArrival);
            onTimeRate = Math.Round((double)onTimeCount / deliveredTrips.Count * 100, 1);
        }

        // Count alerts belonging to trips assigned to this driver
        var alertsCount = await db.Alerts
            .AsNoTracking()
            .CountAsync(a => a.Trip != null && a.Trip.DriverId == driverId, cancellationToken);

        return new DriverDashboardResponseDto
        {
            TripsThisMonth = tripsThisMonth,
            OnTimeRate = onTimeRate,
            AlertsCount = alertsCount
        };
    }
}