using TruckTrack.Core.DTOs.Reports;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Repository;

public interface ITripRepository
{
    Task<bool> ReferenceExistsAsync(string reference, CancellationToken cancellationToken = default);
    Task<Customer?> GetCustomerByIdAsync(int customerId, CancellationToken cancellationToken = default);
    Task<Dictionary<int, Zone>> GetZonesByIdsAsync(IEnumerable<int> zoneIds, CancellationToken cancellationToken = default);
    Task AddAsync(Trip trip, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<Trip?> GetTripWithDetailsByIdAsync(int tripId, CancellationToken cancellationToken = default);
    Task<Truck?> GetTruckByIdAsync(int truckId, CancellationToken cancellationToken = default);
    Task<User?> GetDriverWithRoleByIdAsync(int driverId, CancellationToken cancellationToken = default);
    Task<Trip?> GetInTransitTripByDriverIdAsync(int driverId, CancellationToken cancellationToken = default);
    Task<List<ActiveTruckLocationDto>> GetInTransitTruckLocationsAsync(CancellationToken cancellationToken = default);
    Task<List<TripStop>> GetPendingStopsWithZonesByTripIdAsync(int tripId, CancellationToken cancellationToken = default);
    Task<List<TripReportDto>> GetTripsForReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default);
    Task<bool> HasActiveOrOverlappingTruckTripAsync(int truckId, int excludeTripId, DateTime plannedStart, DateTime expectedArrival, CancellationToken cancellationToken = default);
    Task<bool> HasActiveOrOverlappingDriverTripAsync(int driverId, int excludeTripId, DateTime plannedStart, DateTime expectedArrival, CancellationToken cancellationToken = default);
    Task<bool> HasActiveTruckTripAsync(int truckId, int excludeTripId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveDriverTripAsync(int driverId, int excludeTripId, CancellationToken cancellationToken = default);
    Task<(List<Trip> Items, int TotalCount)> GetPagedTripsAsync(GetTripsQueryDto queryDto, CancellationToken cancellationToken = default);
    Task<List<Trip>> GetTripsByDriverIdAsync(int driverId, TripStatus? status = null, CancellationToken cancellationToken = default);

    Task<bool> HasInTransitTruckTripAsync(int truckId, int excludeTripId, CancellationToken cancellationToken = default);

    Task<bool> HasInTransitDriverTripAsync(int driverId, int excludeTripId, CancellationToken cancellationToken = default);
    Task<Trip?> GetTripPageDetailsByIdAsync(int tripId, CancellationToken cancellationToken = default);
    Task<Trip?> GetTripByTrackingTokenAsync(string trackingToken, CancellationToken cancellationToken = default);
    Task AddPodUploadHistoryAsync(PodUploadHistory history, CancellationToken cancellationToken = default);
    Task<PodUploadHistory?> GetPodUploadHistoryByIdAsync(int historyId, CancellationToken cancellationToken = default);
    Task<List<int>> GetPendingPodHistoryIdsAsync(CancellationToken cancellationToken = default);
}