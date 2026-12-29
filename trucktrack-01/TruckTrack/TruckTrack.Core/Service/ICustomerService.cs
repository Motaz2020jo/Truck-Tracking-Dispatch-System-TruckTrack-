using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Customers;

namespace TruckTrack.Core.Service;

public interface ICustomerService
{
    Task<PagedResultDto<CustomerResponseDto>> GetAllAsync(CustomerQueryParameters query, CancellationToken cancellationToken = default);
    Task<CustomerResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CustomerResponseDto> CreateAsync(CreateCustomerDto dto, CancellationToken cancellationToken = default);
    Task<CustomerResponseDto> UpdateAsync(int id,UpdateCustomerDto dto,CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}