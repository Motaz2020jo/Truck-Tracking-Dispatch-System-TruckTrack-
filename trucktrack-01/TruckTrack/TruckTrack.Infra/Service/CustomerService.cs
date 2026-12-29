using FluentValidation;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Customers;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Service;

namespace TruckTrack.Infra.Service;

public class CustomerService(
    ICustomerRepository customerRepository,
    IValidator<CreateCustomerDto> createCustomerValidator,
    IValidator<UpdateCustomerDto> updateCustomerValidator) : ICustomerService
{
    // Retrieve a filtered, sorted, and paginated list of customers
    public async Task<PagedResultDto<CustomerResponseDto>> GetAllAsync(CustomerQueryParameters query,CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await customerRepository.GetPagedAsync(query, cancellationToken);

        return new PagedResultDto<CustomerResponseDto>
        {
            Items = items.Select(c => c.ToDto()).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    // Retrieve a single customer by ID and throw NotFoundException if missing
    public async Task<CustomerResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new BadRequestException("Customer ID must be greater than zero.");

        var customer = await customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer with ID {id} was not found.");

        return customer.ToDto();
    }

    // Validate input, map to entity, and create a new customer
    public async Task<CustomerResponseDto> CreateAsync(CreateCustomerDto dto,CancellationToken cancellationToken = default)
    {
        var validationResult = await createCustomerValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
            throw new BadRequestException(errors);
        }

        var customer = dto.ToEntity();
        var created = await customerRepository.CreateAsync(customer, cancellationToken);
        return created.ToDto();
    }

    // Validate input, update an existing customer, and return the updated DTO
    public async Task<CustomerResponseDto> UpdateAsync(int id, UpdateCustomerDto dto, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new BadRequestException("Customer ID must be greater than zero.");

        var customer = await customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer with ID {id} was not found.");

        var validationResult = await updateCustomerValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
            throw new BadRequestException(errors);
        }

        customer.MapTo(dto);
        await customerRepository.UpdateAsync(customer, cancellationToken);
        return customer.ToDto();
    }

    // Delete a customer only when no dependent trips or active zones exist
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new BadRequestException("Customer ID must be greater than zero.");

        var customer = await customerRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Customer with ID {id} was not found.");

        // Prevent deletion if the customer is referenced by any trip
        var hasTrips = await customerRepository.HasTripsAsync(id, cancellationToken);
        if (hasTrips)
        {
            throw new ConflictException(
                $"Customer '{customer.Name}' cannot be deleted because they have existing trips. Deactivate the customer instead.");
        }

        // Prevent deletion if the customer has active linked zones
        var hasZones = await customerRepository.HasZonesAsync(id, cancellationToken);
        if (hasZones)
        {
            throw new ConflictException(
                $"Customer '{customer.Name}' cannot be deleted because they have linked zones. Deactivate the customer instead.");
        }

        await customerRepository.DeleteAsync(customer, cancellationToken);
    }
}