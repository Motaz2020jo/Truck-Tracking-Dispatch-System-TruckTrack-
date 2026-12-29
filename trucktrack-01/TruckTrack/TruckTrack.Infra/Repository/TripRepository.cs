using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.DTOs.Reports;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Enums;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repository;

public class TripRepository : ITripRepository
{
    private readonly AppDbContext _context;

    public TripRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ReferenceExistsAsync(string reference, CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AnyAsync(t => t.Reference == reference, cancellationToken);
    }

    public async Task<Customer?> GetCustomerByIdAsync(int customerId, CancellationToken cancellationToken = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
    }

    public async Task<Dictionary<int, Zone>> GetZonesByIdsAsync(IEnumerable<int> zoneIds, CancellationToken cancellationToken = default)
    {
        return await _context.Zones
            .AsNoTracking()
            .Where(z => zoneIds.Contains(z.Id))
            .ToDictionaryAsync(z => z.Id, cancellationToken);
    }

    public async Task AddAsync(Trip trip, CancellationToken cancellationToken = default)
    {
        await _context.Trips.AddAsync(trip, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Trip?> GetTripWithDetailsByIdAsync(int tripId, CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .Include(t => t.Truck)
            .Include(t => t.Driver)
            .Include(t => t.Stops)
                .ThenInclude(s => s.Zone)
            .Include(t => t.Stops)
                .ThenInclude(s => s.PodUploadHistories)
            .AsSplitQuery()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);
    }

    public async Task<Truck?> GetTruckByIdAsync(int truckId, CancellationToken cancellationToken = default)
    {
        return await _context.Trucks
            .FirstOrDefaultAsync(t => t.Id == truckId, cancellationToken);
    }

    public async Task<User?> GetDriverWithRoleByIdAsync(int driverId, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == driverId, cancellationToken);
    }

    public async Task<Trip?> GetInTransitTripByDriverIdAsync(int driverId, CancellationToken cancellationToken = default)
    {
        return await _context.Trips.Include(t => t.Truck)
            .Include(t => t.Driver)
            .FirstOrDefaultAsync(t => t.DriverId == driverId && t.Status == TripStatus.InTransit, cancellationToken);
    }

    public async Task<List<ActiveTruckLocationDto>> GetInTransitTruckLocationsAsync(CancellationToken cancellationToken)
    {
        return await _context.Trips.AsNoTracking().
            Where(t => t.Status == TripStatus.InTransit && t.TruckId.HasValue && t.DriverId.HasValue && t.LocationPings.Any())
            .Select(t => new
            {
                Trip = t,
                LatestPing = t.LocationPings.OrderByDescending(p => p.RecordedAt).First()
            })
            .Select(tripData => new ActiveTruckLocationDto
            {
                TripId = tripData.Trip.Id,
                TruckId = tripData.Trip.TruckId!.Value,
                TruckPlateNumber = tripData.Trip.Truck!.PlateNumber,
                DriverId = tripData.Trip.DriverId!.Value,
                DriverName = tripData.Trip.Driver!.FullName,

                Latitude = tripData.LatestPing.Latitude,
                Longitude = tripData.LatestPing.Longitude,
                SpeedKmh = tripData.LatestPing.SpeedKmh,
                LastUpdateTime = tripData.LatestPing.RecordedAt
            }).ToListAsync(cancellationToken);
    }

    public async Task<List<TripStop>> GetPendingStopsWithZonesByTripIdAsync(int tripId, CancellationToken cancellationToken = default)
    {
        return await _context.TripStops.Where(t => t.TripId == tripId && t.ArrivedAt == null).Include(t => t.Zone).ToListAsync(cancellationToken);
    }

    public async Task<List<TripReportDto>> GetTripsForReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
    {
        var query = _context.Trips.AsNoTracking();

        if(fromDate.HasValue && toDate.HasValue)
        {
            var fromDateUtc = DateTime.SpecifyKind(fromDate.Value.Date,DateTimeKind.Utc);

            var toDateExclusiveUtc = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1),DateTimeKind.Utc);
            query = query.Where(t => t.PlannedStart >= fromDateUtc && t.PlannedStart < toDateExclusiveUtc);
        }
        return await query.Select(t => new TripReportDto
        {
            TripId = t.Id,
            TripReference = t.Reference,
            CustomerName = t.CustomerName,

            TruckPlateNumber = t.Truck != null ? t.Truck.PlateNumber : null,
            TruckModel = t.Truck != null ? t.Truck.Model : null,

            DriverName = t.Driver != null ? t.Driver.FullName : null,

            PlannedStart = t.PlannedStart,
            ExpectedArrival = t.ExpectedArrival,
            StartedAt = t.StartedAt,
            DeliveredAt = t.DeliveredAt,
            CompletedAt = t.CompletedAt,
            Status = t.Status,
            AlertsCount = t.Alerts.Count
        }).ToListAsync(cancellationToken);
    }

    public async Task<bool> HasActiveOrOverlappingTruckTripAsync(
        int truckId,
        int excludeTripId,
        DateTime plannedStart,
        DateTime expectedArrival,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AnyAsync(t =>
                t.Id != excludeTripId &&
                t.TruckId == truckId &&
                t.Status != TripStatus.Delivered &&
                t.Status != TripStatus.Completed &&
                t.Status != TripStatus.Cancelled &&
                (t.Status == TripStatus.Dispatched ||
                 t.Status == TripStatus.InTransit ||
                 (t.PlannedStart < expectedArrival && t.ExpectedArrival > plannedStart)),
                cancellationToken);
    }

    public async Task<bool> HasActiveOrOverlappingDriverTripAsync(
        int driverId,
        int excludeTripId,
        DateTime plannedStart,
        DateTime expectedArrival,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AnyAsync(t =>
                t.Id != excludeTripId &&
                t.DriverId == driverId &&
                t.Status != TripStatus.Delivered &&
                t.Status != TripStatus.Completed &&
                t.Status != TripStatus.Cancelled &&
                (t.Status == TripStatus.Dispatched ||
                 t.Status == TripStatus.InTransit ||
                 (t.PlannedStart < expectedArrival && t.ExpectedArrival > plannedStart)),
                cancellationToken);
    }

    public async Task<bool> HasActiveTruckTripAsync(
        int truckId,
        int excludeTripId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .AnyAsync(t =>
                t.Id != excludeTripId &&
                t.TruckId == truckId &&
                (t.Status == TripStatus.Dispatched || t.Status == TripStatus.InTransit),
                cancellationToken);
    }

    public async Task<bool> HasActiveDriverTripAsync(
        int driverId,
        int excludeTripId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .AnyAsync(t =>
                t.Id != excludeTripId &&
                t.DriverId == driverId &&
                (t.Status == TripStatus.Dispatched || t.Status == TripStatus.InTransit),
                cancellationToken);
    }

    public async Task<(List<Trip> Items, int TotalCount)> GetPagedTripsAsync(
    GetTripsQueryDto queryDto,
    CancellationToken cancellationToken = default)
    {
        var query = _context.Trips
            .AsNoTracking()
            .Include(t => t.Truck)
            .Include(t => t.Driver)
            .Include(t => t.Stops)
                .ThenInclude(s => s.Zone)
            .AsQueryable();

        // 1. Search by Reference or CustomerName (case-insensitive in PostgreSQL)
        if (!string.IsNullOrWhiteSpace(queryDto.Search))
        {
            var searchPattern = $"%{queryDto.Search.Trim()}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.Reference, searchPattern) ||
                EF.Functions.ILike(t.CustomerName, searchPattern));
        }

        // 2. Filters
        if (queryDto.Status.HasValue)
        {
            query = query.Where(t => t.Status == queryDto.Status.Value);
        }

        if (queryDto.CustomerId.HasValue)
        {
            query = query.Where(t => t.CustomerId == queryDto.CustomerId.Value);
        }

        if (queryDto.DriverId.HasValue)
        {
            query = query.Where(t => t.DriverId == queryDto.DriverId.Value);
        }

        if (queryDto.TruckId.HasValue)
        {
            query = query.Where(t => t.TruckId == queryDto.TruckId.Value);
        }

        if (queryDto.FromDate.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(
                EnsureUtc(queryDto.FromDate.Value).Date,
                DateTimeKind.Utc);
            query = query.Where(t => t.PlannedStart >= fromUtc);
        }

        if (queryDto.ToDate.HasValue)
        {
            var toExclusiveUtc = DateTime.SpecifyKind(
                EnsureUtc(queryDto.ToDate.Value).Date.AddDays(1),
                DateTimeKind.Utc);
            query = query.Where(t => t.PlannedStart < toExclusiveUtc);
        }

        // 3. Total count before pagination
        var totalCount = await query.CountAsync(cancellationToken);

        // 4. Sorting
        var isAscending = queryDto.SortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase);
        query = queryDto.SortBy.Trim().ToLowerInvariant() switch
        {
            "reference" => isAscending
                ? query.OrderBy(t => t.Reference).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.Reference).ThenByDescending(t => t.Id),
            "customername" => isAscending
                ? query.OrderBy(t => t.CustomerName).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.CustomerName).ThenByDescending(t => t.Id),
            "expectedarrival" => isAscending
                ? query.OrderBy(t => t.ExpectedArrival).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.ExpectedArrival).ThenByDescending(t => t.Id),
            "status" => isAscending
                ? query.OrderBy(t => t.Status).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.Status).ThenByDescending(t => t.Id),
            _ => isAscending
                ? query.OrderBy(t => t.PlannedStart).ThenBy(t => t.Id)
                : query.OrderByDescending(t => t.PlannedStart).ThenByDescending(t => t.Id)
        };

        // 5. Pagination
        var items = await query
            .Skip((queryDto.PageNumber - 1) * queryDto.PageSize)
            .Take(queryDto.PageSize)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<List<Trip>> GetTripsByDriverIdAsync(
    int driverId,
    TripStatus? status = null,
    CancellationToken cancellationToken = default)
    {
        var query = _context.Trips
            .AsNoTracking()
            .Include(t => t.Truck)
            .Include(t => t.Driver)
            .Include(t => t.Stops)
                .ThenInclude(s => s.Zone)
            .Include(t => t.Stops)
                .ThenInclude(s => s.PodUploadHistories)
            .Where(t => t.DriverId == driverId);

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        return await query
            .OrderBy(t =>
                t.Status == TripStatus.InTransit ? 0 :
                t.Status == TripStatus.Dispatched ? 1 :
                t.Status == TripStatus.Planned ? 2 : 3)
            .ThenByDescending(t => t.PlannedStart)
            .ThenByDescending(t => t.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasInTransitTruckTripAsync(
        int truckId,
        int excludeTripId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .AnyAsync(t =>
                t.Id != excludeTripId &&
                t.TruckId == truckId &&
                t.Status == TripStatus.InTransit,
                cancellationToken);
    }

    public async Task<bool> HasInTransitDriverTripAsync(
        int driverId,
        int excludeTripId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .AnyAsync(t =>
                t.Id != excludeTripId &&
                t.DriverId == driverId &&
                t.Status == TripStatus.InTransit,
                cancellationToken);
    }

    public async Task<Trip?> GetTripByTrackingTokenAsync(
    string trackingToken,
    CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(t => t.Stops)
                .ThenInclude(s => s.Zone)
            .Include(t => t.LocationPings
                .OrderByDescending(p => p.RecordedAt)
                .Take(1))
            .FirstOrDefaultAsync(t => t.TrackingToken == trackingToken, cancellationToken);
    }

    private static DateTime EnsureUtc(DateTime dateTime) => dateTime.Kind switch
    {
        DateTimeKind.Utc => dateTime,
        DateTimeKind.Local => dateTime.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
    };


    // Load full trip details along with truck, driver, stops with zones, alerts, and location pings
    public async Task<Trip?> GetTripPageDetailsByIdAsync(int tripId, CancellationToken cancellationToken = default)
    {
        return await _context.Trips
            .AsNoTracking()
            .Include(t => t.Truck)
            .Include(t => t.Driver)
            .Include(t => t.Stops)
                .ThenInclude(s => s.Zone)
            .Include(t => t.Stops)
                .ThenInclude(s => s.PodUploadHistories)
            .Include(t => t.Alerts)
            .Include(t => t.LocationPings)
            .AsSplitQuery()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == tripId, cancellationToken);
    }

    public async Task AddPodUploadHistoryAsync(PodUploadHistory history, CancellationToken cancellationToken = default)
    {
        await _context.PodUploadHistories.AddAsync(history, cancellationToken);
    }

    public async Task<PodUploadHistory?> GetPodUploadHistoryByIdAsync(int historyId, CancellationToken cancellationToken = default)
    {
        return await _context.PodUploadHistories
            .IgnoreQueryFilters()
            .Include(h => h.TripStop)
                .ThenInclude(s => s.Trip)
            .Include(h => h.TripStop)
                .ThenInclude(s => s.Zone)
            .FirstOrDefaultAsync(h => h.Id == historyId, cancellationToken);
    }
    public async Task<List<int>> GetPendingPodHistoryIdsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.PodUploadHistories
            .AsNoTracking()
            .Where(h => h.VerificationStatus == PodVerificationStatus.Pending)
            .OrderBy(h => h.UploadedAt)
            .Select(h => h.Id)
            .ToListAsync(cancellationToken);
    }
}