using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Repositry;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repository
{
    public class LocationPingRepository(AppDbContext _context) : ILocationPingRepository
    {
        public async Task AddLocationPingAsync(LocationPing ping, CancellationToken cancellationToken = default)
        {
            await _context.LocationPings.AddAsync(ping, cancellationToken);
        }

        public async Task<List<LocationPing>> GetLocationPingsForTripsAsync(List<int> tripIds, CancellationToken cancellationToken = default)
        {
            return await _context.LocationPings.AsNoTracking()
                .Where(p => tripIds.Contains(p.TripId)).OrderBy(p => p.TripId)
                .ThenBy(p => p.RecordedAt).ToListAsync(cancellationToken);
        }
    }
}
