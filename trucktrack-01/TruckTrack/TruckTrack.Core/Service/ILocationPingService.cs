using TruckTrack.Core.DTOs.LocationPings;

namespace TruckTrack.Core.Service
{
    public interface ILocationPingService
    {
        Task ReceivePingAsync(int driverId, CreateLocationPingDto dto, CancellationToken cancellationToken = default);
    }
}
