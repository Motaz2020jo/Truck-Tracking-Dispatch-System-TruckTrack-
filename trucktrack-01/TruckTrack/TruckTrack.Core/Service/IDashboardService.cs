using TruckTrack.Core.DTOs.Dashboard;

namespace TruckTrack.Core.Interfaces.Services; 

public interface IDashboardService
{
    Task<DashboardKpisResponseDto> GetKpisAsync(CancellationToken cancellationToken = default);
    Task<DashboardChartsResponseDto> GetChartsAsync(CancellationToken cancellationToken = default);

    Task<DriverDashboardResponseDto> GetDriverDashboardAsync(int driverId, CancellationToken cancellationToken = default);
}