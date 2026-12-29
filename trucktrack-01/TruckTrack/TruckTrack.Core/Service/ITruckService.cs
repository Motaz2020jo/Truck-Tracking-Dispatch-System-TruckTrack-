using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;


namespace TruckTrack.Core.Service
{
    public interface ITruckService
    {
        Task<PagedResultDto<TruckResponseDto>> GetAllTrucks(TruckQueryParameters query, CancellationToken cancellationToken = default); 
        Task<TruckResponseDto> GetTruckById(int id, CancellationToken cancellationToken = default);
        Task<TruckResponseDto> CreateTruck(CreateTruckDto dto, CancellationToken cancellationToken = default);
        Task<TruckResponseDto> UpdateTruck(int id, UpdateTruckDto dto, CancellationToken cancellationToken = default);

        Task<bool> DeleteTruck(int id, CancellationToken cancellationToken = default);

    }
}
