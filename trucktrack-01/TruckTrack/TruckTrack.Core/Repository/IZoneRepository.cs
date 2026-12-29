

using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository
{
    public interface IZoneRepository
    {
        Task<List<Zone>> GetAllZones();
        Task<Zone?> GetZoneById(int id);
        Task<List<Zone>> GetRestrictedZonesAsync(CancellationToken cancellationToken = default);
        Task<Zone> CreateZone(Zone zone);
        Task<Zone?> UpdateZone(Zone zone);
        Task<bool> DeleteZone(Zone zone);
        Task<bool> HasActiveTrips(int zoneId);
        Task<(List<Zone> Items, int TotalCount)> GetPagedZones(ZoneQueryParameters query);
        Task<bool> CustomerExists(int customerId);

    }
}
