using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;


namespace TruckTrack.Infra.Repositories
{
    public class ZoneRepository(AppDbContext db) : IZoneRepository
    {
        public async Task<List<Zone>> GetAllZones()
        {
            return await db.Zones
                .AsNoTracking()
                .OrderBy(z => z.Id)
                .ToListAsync();
        }

        public async Task<Zone?> GetZoneById(int id)
        {
            return await db.Zones
                .Include(z => z.Customer)
                .FirstOrDefaultAsync(z => z.Id == id && !z.IsDeleted);
        }

        public async Task<List<Zone>> GetRestrictedZonesAsync(CancellationToken cancellationToken = default)
        {
            return await db.Zones.AsNoTracking().Where(z => z.Type == ZoneType.Restricted).ToListAsync(cancellationToken);
        }

        public async Task<Zone> CreateZone(Zone zone)
        {
            db.Zones.Add(zone);
            await db.SaveChangesAsync();
            return zone;
        }

        public async Task<Zone?> UpdateZone(Zone zone)
        {
          db.Zones.Update(zone);
            await db.SaveChangesAsync();
            return zone;
        }

        public async Task<bool> DeleteZone(Zone zone)
        {
            db.Zones.Remove(zone);
            await db.SaveChangesAsync();
            return true;
        }
        public async Task<bool> HasActiveTrips(int zoneId)
        {
            return await db.TripStops.AnyAsync(ts =>
                ts.ZoneId == zoneId &&
                (ts.Trip.Status == TripStatus.Planned ||
                 ts.Trip.Status == TripStatus.Dispatched ||
                 ts.Trip.Status == TripStatus.InTransit));
        }
        public async Task<(List<Zone> Items, int TotalCount)> GetPagedZones(ZoneQueryParameters query)
        {
            var zonesQuery = db.Zones
                .AsNoTracking()
                .Where(z => !z.IsDeleted)
                .AsQueryable();

            if (query.Type.HasValue)
            {
                zonesQuery = zonesQuery.Where(z => z.Type == query.Type.Value);
            }

            if (query.CustomerId.HasValue)
            {
                zonesQuery = zonesQuery.Where(z => z.CustomerId == query.CustomerId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var searchTerm = query.Search.Trim();
                zonesQuery = zonesQuery.Where(z =>
                    EF.Functions.ILike(z.Name, $"%{searchTerm}%"));
            }

            var totalCount = await zonesQuery.CountAsync();

            zonesQuery = query.SortBy?.Trim().ToLowerInvariant() switch
            {
                "name" => query.SortDescending
                    ? zonesQuery.OrderByDescending(z => z.Name).ThenByDescending(z => z.Id)
                    : zonesQuery.OrderBy(z => z.Name).ThenBy(z => z.Id),

                "type" => query.SortDescending
                    ? zonesQuery.OrderByDescending(z => z.Type).ThenByDescending(z => z.Id)
                    : zonesQuery.OrderBy(z => z.Type).ThenBy(z => z.Id),

                "radiusmeters" or "radius" => query.SortDescending
                    ? zonesQuery.OrderByDescending(z => z.RadiusMeters).ThenByDescending(z => z.Id)
                    : zonesQuery.OrderBy(z => z.RadiusMeters).ThenBy(z => z.Id),

                _ => query.SortDescending
                    ? zonesQuery.OrderByDescending(z => z.Id)
                    : zonesQuery.OrderBy(z => z.Id)
            };

            var items = await zonesQuery
                .Include(z => z.Customer)
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<bool> CustomerExists(int customerId)
        {
            return await db.Customers.AnyAsync(c => c.Id == customerId);
        }

    }
}