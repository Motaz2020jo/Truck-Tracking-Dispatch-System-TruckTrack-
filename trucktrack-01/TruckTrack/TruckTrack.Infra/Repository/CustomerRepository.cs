using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.DTOs.Customers;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repositories;

public class CustomerRepository(AppDbContext db) : ICustomerRepository
{
    // Retrieve a single tracked customer entity by its ID
    public async Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Customers
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    // Add a new customer entity and persist changes to PostgreSQL
    public async Task<Customer> CreateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        db.Customers.Add(customer);
        await db.SaveChangesAsync(cancellationToken);
        return customer;
    }

    // Mark an existing customer entity as modified and save changes
    public async Task<Customer> UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        db.Customers.Update(customer);
        await db.SaveChangesAsync(cancellationToken);
        return customer;
    }

    // Remove an existing customer entity and persist the deletion
    public async Task DeleteAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        db.Customers.Remove(customer);
        await db.SaveChangesAsync(cancellationToken);
    }

    // Check whether any trip references the given customer
    public async Task<bool> HasTripsAsync(int customerId, CancellationToken cancellationToken = default)
    {
        return await db.Trips
            .AsNoTracking()
            .AnyAsync(t => t.CustomerId == customerId, cancellationToken);
    }

    // Check whether any active (non-deleted) zone references the given customer
    public async Task<bool> HasZonesAsync(int customerId, CancellationToken cancellationToken = default)
    {
        return await db.Zones
            .AsNoTracking()
            .AnyAsync(z => z.CustomerId == customerId && !z.IsDeleted, cancellationToken);
    }

    // Query filtered, searched, sorted, and paginated customers along with total matching count
    public async Task<(List<Customer> Items, int TotalCount)> GetPagedAsync(CustomerQueryParameters query,CancellationToken cancellationToken = default)
    {
        // Build a read-only queryable pipeline without entity change tracking
        var customersQuery = db.Customers
            .AsNoTracking()
            .AsQueryable();

        // Filter by active status when provided
        if (query.IsActive.HasValue)
        {
            customersQuery = customersQuery.Where(c => c.IsActive == query.IsActive.Value);
        }

        // Perform case-insensitive partial search across name, email, and phone using PostgreSQL ILIKE
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var searchTerm = query.Search.Trim();
            customersQuery = customersQuery.Where(c =>
                EF.Functions.ILike(c.Name, $"%{searchTerm}%") ||
                EF.Functions.ILike(c.Email, $"%{searchTerm}%") ||
                EF.Functions.ILike(c.Phone, $"%{searchTerm}%"));
        }

        // Compute total matching records before slicing the requested page
        var totalCount = await customersQuery.CountAsync(cancellationToken);

        // Sort customers by the requested column, with Id as a secondary sort for consistent pages
        customersQuery = query.SortBy?.Trim().ToLowerInvariant() switch
        {
            "name" => query.SortDescending
                ? customersQuery.OrderByDescending(c => c.Name).ThenByDescending(c => c.Id)
                : customersQuery.OrderBy(c => c.Name).ThenBy(c => c.Id),

            "email" => query.SortDescending
                ? customersQuery.OrderByDescending(c => c.Email).ThenByDescending(c => c.Id)
                : customersQuery.OrderBy(c => c.Email).ThenBy(c => c.Id),

            "isactive" or "active" => query.SortDescending
                ? customersQuery.OrderByDescending(c => c.IsActive).ThenByDescending(c => c.Id)
                : customersQuery.OrderBy(c => c.IsActive).ThenBy(c => c.Id),

            _ => query.SortDescending
                ? customersQuery.OrderByDescending(c => c.Id)
                : customersQuery.OrderBy(c => c.Id)
        };

        // Apply pagination window and execute the query
        var items = await customersQuery
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}