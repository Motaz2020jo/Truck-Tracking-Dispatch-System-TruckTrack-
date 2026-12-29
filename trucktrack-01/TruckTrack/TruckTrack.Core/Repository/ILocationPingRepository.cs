using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repositry
{
    public interface ILocationPingRepository
    {
        Task AddLocationPingAsync(LocationPing ping, CancellationToken cancellationToken = default);
        Task<List<LocationPing>> GetLocationPingsForTripsAsync(List<int> tripIds, CancellationToken cancellationToken = default);
    }
}
