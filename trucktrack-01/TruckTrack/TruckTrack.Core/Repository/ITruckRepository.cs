using TruckTrack.Core.Entities;
using TruckTrack.Core.DTOs.Trucks;
namespace TruckTrack.Core.Repository
{
    public interface ITruckRepository
    {
        Task<List<Truck>> GetAllTrucks(CancellationToken cancellationToken = default);
        Task<Truck?> GetTruckById(int id, CancellationToken cancellationToken = default);
        Task<Truck> CreateTruck(Truck truck, CancellationToken cancellationToken = default);
        Task<Truck?> UpdateTruck(Truck truck, CancellationToken cancellationToken = default);
        Task<bool> DeleteTruck(int id, CancellationToken cancellationToken = default);
        Task<(List<Truck> Items, int TotalCount)> GetPagedTrucks(TruckQueryParameters query, CancellationToken cancellationToken = default);
        Task<bool> HasTripsAsync(int truckId);
    }
}