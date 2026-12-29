using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Service
{
    public interface IZoneService
    {
        Task<PagedResultDto<ZoneResponseDto>> GetAllZones(ZoneQueryParameters query);
        Task<ZoneResponseDto> GetZoneById(int id);
        Task<ZoneResponseDto> CreateZone(CreateZoneDto dto);
        Task<ZoneResponseDto> UpdateZone(int id, UpdateZoneDto dto);
        Task DeleteZone(int id);
    }
}
