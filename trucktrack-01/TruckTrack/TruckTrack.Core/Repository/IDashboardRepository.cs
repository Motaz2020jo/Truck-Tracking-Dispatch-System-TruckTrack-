using TruckTrack.Core.DTOs.Dashboard;

namespace TruckTrack.Core.Interfaces;

public interface IDashboardRepository
{
    Task<int> CountTrucksOnTheRoadAsync(CancellationToken cancellationToken = default);
    Task<int> CountTripsPlannedForDateAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);
    Task<(int OnTimeCount, int TotalDeliveredCount)> GetDeliveryStatsSinceAsync(DateTime fromUtc, CancellationToken cancellationToken = default);
    Task<int> CountOpenAlertsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DateTime>> GetDeliveredTripTimestampsSinceAsync(DateTime fromUtc,CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlertCountByTypeDto>> GetAlertCountsByTypeSinceAsync(DateTime fromUtc, CancellationToken cancellationToken = default);

    Task<DriverDashboardResponseDto> GetDriverDashboardAsync(int driverId, CancellationToken cancellationToken = default);
}