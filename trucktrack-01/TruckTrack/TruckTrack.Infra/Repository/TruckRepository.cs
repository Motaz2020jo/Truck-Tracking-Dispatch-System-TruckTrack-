using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repository
{
    public class TruckRepository(AppDbContext db) : ITruckRepository
    {
        // Retrieve all trucks as read-only records ordered by newest ID first
        public async Task<List<Truck>> GetAllTrucks(CancellationToken cancellationToken = default)
        {
            return await db.Trucks
                .AsNoTracking()
                .OrderByDescending(t => t.Id)
                .ToListAsync(cancellationToken);
        }

        // Retrieve a single tracked truck entity by its ID
        public async Task<Truck?> GetTruckById(int id, CancellationToken cancellationToken = default)
        {
            return await db.Trucks
                .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        }

        // Add a new truck entity and persist changes to PostgreSQL
        public async Task<Truck> CreateTruck(Truck truck, CancellationToken cancellationToken = default)
        {
            await db.Trucks.AddAsync(truck, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return truck;
        }

        // Update mutable fields of an existing truck if found
        public async Task<Truck?> UpdateTruck(Truck truck, CancellationToken cancellationToken = default)
        {
            var existing = await db.Trucks.FirstOrDefaultAsync(t => t.Id == truck.Id, cancellationToken);
            if (existing is null)
            {
                return null;
            }

            existing.PlateNumber = truck.PlateNumber;
            existing.Model = truck.Model;
            existing.CapacityTons = truck.CapacityTons;
            existing.Status = truck.Status;
            existing.PhotoUrl = truck.PhotoUrl;

            await db.SaveChangesAsync(cancellationToken);
            return existing;
        }

        // Delete a truck by ID and return whether a matching record existed
        public async Task<bool> DeleteTruck(int id, CancellationToken cancellationToken = default)
        {
            var existing = await db.Trucks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
            if (existing is null)
            {
                return false;
            }

            db.Trucks.Remove(existing);
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }

        // Query filtered, searched, sorted, and paginated trucks along with total matching count
        public async Task<(List<Truck> Items, int TotalCount)> GetPagedTrucks(
            TruckQueryParameters query,
            CancellationToken cancellationToken = default)
        {
            // Use AsNoTracking since paged read queries do not require entity change tracking
            var trucksQuery = db.Trucks.AsNoTracking();

            // Filter by truck status when specified
            if (query.Status.HasValue)
            {
                trucksQuery = trucksQuery.Where(t => t.Status == query.Status.Value);
            }

            // Perform case-insensitive partial search on plate number and model using PostgreSQL ILIKE
            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var searchTerm = query.Search.Trim();
                trucksQuery = trucksQuery.Where(t =>
                    EF.Functions.ILike(t.PlateNumber, $"%{searchTerm}%") ||
                    EF.Functions.ILike(t.Model, $"%{searchTerm}%"));
            }

            // Compute total matching records before applying pagination
            var totalCount = await trucksQuery.CountAsync(cancellationToken);

            // Sort trucks by the requested column, with Id as a secondary sort for consistent pages
            trucksQuery = query.SortBy?.Trim().ToLowerInvariant() switch
            {
                "platenumber" or "plate" => query.SortDescending
                    ? trucksQuery.OrderByDescending(t => t.PlateNumber).ThenByDescending(t => t.Id)
                    : trucksQuery.OrderBy(t => t.PlateNumber).ThenBy(t => t.Id),

                "model" => query.SortDescending
                    ? trucksQuery.OrderByDescending(t => t.Model).ThenByDescending(t => t.Id)
                    : trucksQuery.OrderBy(t => t.Model).ThenBy(t => t.Id),

                "capacitytons" or "capacity" => query.SortDescending
                    ? trucksQuery.OrderByDescending(t => t.CapacityTons).ThenByDescending(t => t.Id)
                    : trucksQuery.OrderBy(t => t.CapacityTons).ThenBy(t => t.Id),

                "status" => query.SortDescending
                    ? trucksQuery.OrderByDescending(t => t.Status).ThenByDescending(t => t.Id)
                    : trucksQuery.OrderBy(t => t.Status).ThenBy(t => t.Id),

                _ => query.SortDescending
                    ? trucksQuery.OrderByDescending(t => t.Id)
                    : trucksQuery.OrderBy(t => t.Id)
            };

            // Slice the ordered query into the requested page
            var items = await trucksQuery
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }
        
        // Check whether the truck is associated with any existing trips
        public async Task<bool> HasTripsAsync(int truckId)
        {
            return await db.Trips.AnyAsync(t => t.TruckId == truckId);
        }
    }
}