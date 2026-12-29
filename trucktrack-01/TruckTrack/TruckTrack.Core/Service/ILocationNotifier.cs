using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.DTOs.LocationPings;
using TruckTrack.Core.DTOs.Trucks;

namespace TruckTrack.Core.Service
{
    public interface ILocationNotifier
    {
        Task SendLocationPingToDispatchersAsync(LocationPingResponseDto dto, CancellationToken cancellationToken = default);
        Task SendTruckLocationUpdateToDispatchersAsync(ActiveTruckLocationDto dto, CancellationToken cancellationToken = default);
        Task SendAlertToDispatchersAsync(AlertResponseDto dto, CancellationToken cancellationToken = default);
    }
}
