using TruckTrack.Core.DTOs.Customers;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task<Customer> UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
    Task DeleteAsync(Customer customer, CancellationToken cancellationToken = default);
    Task<bool> HasTripsAsync(int customerId, CancellationToken cancellationToken = default);
    Task<bool> HasZonesAsync(int customerId, CancellationToken cancellationToken = default);
    Task<(List<Customer> Items, int TotalCount)> GetPagedAsync(CustomerQueryParameters query,CancellationToken cancellationToken = default);
}