using Microsoft.AspNetCore.SignalR;
using TruckTrack.Api.Hubs;
using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.DTOs.LocationPings;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Service;

namespace TruckTrack.Api.Services
{
    public class SignalRLocationNotifier(IHubContext<LocationHub> hubContext) : ILocationNotifier
    {

        public async Task SendLocationPingToDispatchersAsync(LocationPingResponseDto dto, CancellationToken cancellationToken = default)
        {
            await hubContext.Clients.Group("Dispatchers").SendAsync("LocationPingReceived", dto, cancellationToken);
        }

        public async Task SendTruckLocationUpdateToDispatchersAsync(ActiveTruckLocationDto dto, CancellationToken cancellationToken = default)
        {
            await hubContext.Clients.Group("Dispatchers").SendAsync("TruckLocationUpdated", dto, cancellationToken);
        }

        public async Task SendAlertToDispatchersAsync(AlertResponseDto dto, CancellationToken cancellationToken = default)
        {
            await hubContext.Clients.Group("Dispatchers").SendAsync("AlertToDispatchers", dto, cancellationToken);
        }
    }
}
