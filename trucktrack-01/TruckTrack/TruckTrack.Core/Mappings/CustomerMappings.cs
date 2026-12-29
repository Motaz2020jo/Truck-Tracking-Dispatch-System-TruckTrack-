using TruckTrack.Core.DTOs.Customers;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings;

public static class CustomerMappings
{
    public static CustomerResponseDto ToDto(this Customer customer)
    {
        return new CustomerResponseDto
        {
            Id = customer.Id,
            Name = customer.Name,
            Phone = customer.Phone,
            Email = customer.Email,
            IsActive = customer.IsActive
        };
    }

    public static Customer ToEntity(this CreateCustomerDto dto)
    {
        return new Customer
        {
            Name = dto.Name.Trim(),
            Phone = dto.Phone.Trim(),
            Email = dto.Email.Trim(),
            IsActive = dto.IsActive
        };
    }

    public static void MapTo(this Customer customer, UpdateCustomerDto dto)
    {
        customer.Name = dto.Name.Trim();
        customer.Phone = dto.Phone.Trim();
        customer.Email = dto.Email.Trim();
        customer.IsActive = dto.IsActive;
    }
}