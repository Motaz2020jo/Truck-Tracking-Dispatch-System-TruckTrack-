using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Mappings
{
    // Mapping extensions between Zone entities and zone DTOs
    public static class ZoneMappings
    {
        // Map a Zone entity to its response DTO
        public static ZoneResponseDto ToDto(this Zone zone)
        {
            return new ZoneResponseDto
            {
                Id = zone.Id,
                Name = zone.Name,
                Type = zone.Type,
                Latitude = zone.Latitude,
                Longitude = zone.Longitude,
                RadiusMeters = zone.RadiusMeters,
                CustomerId = zone.CustomerId,
                CustomerName = zone.Customer?.Name
            };
        }

        // Create a Zone entity from a creation DTO including optional customer association
        public static Zone ToEntity(this CreateZoneDto dto)
        {
            return new Zone
            {
                Name = dto.Name!.Trim(),
                Type = dto.Type!.Value,
                Latitude = dto.Latitude!.Value,
                Longitude = dto.Longitude!.Value,
                RadiusMeters = dto.RadiusMeters!.Value,
                CustomerId = dto.Type!.Value == ZoneType.Delivery ? dto.CustomerId : null
            };
        }

        // Update an existing Zone entity from an update DTO
        public static void MapTo(this Zone zone, UpdateZoneDto dto)
        {
            zone.Name = dto.Name!.Trim();
            zone.Type = dto.Type!.Value;
            zone.Latitude = dto.Latitude!.Value;
            zone.Longitude = dto.Longitude!.Value;
            zone.RadiusMeters = dto.RadiusMeters!.Value;
            zone.CustomerId = dto.Type!.Value == ZoneType.Delivery ? dto.CustomerId : null;
        }
    }
}