using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Mappings
{
    public static class TruckMappings
    {
        // Map a Truck entity to a TruckResponseDto for API output
        public static TruckResponseDto ToDto(this Truck truck)
        {
            return new TruckResponseDto
            {
                Id = truck.Id,
                PlateNumber = truck.PlateNumber,
                Model = truck.Model,
                CapacityTons = truck.CapacityTons,
                Status = truck.Status,
                PhotoUrl = truck.PhotoUrl
            };
        }

        // Map a CreateTruckDto to a new Truck entity with safe defaults
        public static Truck ToEntity(this CreateTruckDto dto)
        {
            return new Truck
            {
                PlateNumber = dto.PlateNumber,
                Model = dto.Model ?? string.Empty,
                CapacityTons = dto.CapacityTons,
                Status = dto.Status ?? TruckStatus.Available,
                PhotoUrl = dto.PhotoUrl
            };
        }

        // Apply updated fields from UpdateTruckDto onto an existing Truck entity
        public static void MapTo(this Truck truck, UpdateTruckDto dto)
        {
            truck.PlateNumber = dto.PlateNumber;
            truck.Model = dto.Model;
            truck.CapacityTons = dto.CapacityTons;

            // Update status only when a value is provided
            if (dto.Status.HasValue)
            {
                truck.Status = dto.Status.Value;
            }

            // Overwrite PhotoUrl only when a non-empty URL is supplied
            if (!string.IsNullOrWhiteSpace(dto.PhotoUrl))
            {
                truck.PhotoUrl = dto.PhotoUrl;
            }
        }
    }
}