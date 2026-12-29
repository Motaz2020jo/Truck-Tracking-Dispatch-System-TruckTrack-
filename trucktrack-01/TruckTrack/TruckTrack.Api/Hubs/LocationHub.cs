using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TruckTrack.Api.Hubs
{
    [Authorize(Roles = "Admin,Dispatcher")]
    public class LocationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Dispatchers");
            await base.OnConnectedAsync();
        }
    }
}
