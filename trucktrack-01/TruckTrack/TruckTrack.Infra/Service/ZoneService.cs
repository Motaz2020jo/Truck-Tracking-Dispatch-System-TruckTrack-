using FluentValidation;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Zones;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Service;

namespace TruckTrack.Infra.Service;

public class ZoneService(
    IZoneRepository zoneRepository,
    IValidator<CreateZoneDto> createZoneValidator,
    IValidator<UpdateZoneDto> updateZoneValidator) : IZoneService
{
    public async Task<PagedResultDto<ZoneResponseDto>> GetAllZones(ZoneQueryParameters query)
    {
        if (query.Type.HasValue && !Enum.IsDefined(query.Type.Value))
            throw new BadRequestException("Invalid zone type filter value.");

        if (query.CustomerId.HasValue && query.CustomerId.Value <= 0)
            throw new BadRequestException("Customer ID must be greater than zero.");

        var (items, totalCount) = await zoneRepository.GetPagedZones(query);

        return new PagedResultDto<ZoneResponseDto>
        {
            Items = items.Select(z => z.ToDto()).ToList(),
            TotalCount = totalCount,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize
        };
    }

    public async Task<ZoneResponseDto> GetZoneById(int id)
    {
        if (id <= 0)
            throw new BadRequestException("Zone ID must be greater than zero.");

        var zone = await zoneRepository.GetZoneById(id)
            ?? throw new NotFoundException($"Zone with ID {id} was not found.");

        return zone.ToDto();
    }

    public async Task<ZoneResponseDto> CreateZone(CreateZoneDto dto)
    {
        var validationResult = await createZoneValidator.ValidateAsync(dto);
        if (!validationResult.IsValid)
        {
            var errors = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
            throw new BadRequestException(errors);
        }

        if (dto.RadiusMeters > 50000)
            throw new BadRequestException("RadiusMeters cannot exceed 50000 meters.");

        if (dto.Type == ZoneType.Delivery)
        {
            if (!dto.CustomerId.HasValue || dto.CustomerId.Value <= 0)
                throw new BadRequestException("CustomerId is required for Delivery zones.");

            var customerExists = await zoneRepository.CustomerExists(dto.CustomerId.Value);
            if (!customerExists)
                throw new NotFoundException($"Customer with ID {dto.CustomerId.Value} was not found.");
        }
        else
        {
            dto.CustomerId = null;
        }

        var zone = dto.ToEntity();
        var created = await zoneRepository.CreateZone(zone);

        var createdWithCustomer = await zoneRepository.GetZoneById(created.Id) ?? created;
        return createdWithCustomer.ToDto();
    }

    public async Task<ZoneResponseDto> UpdateZone(int id, UpdateZoneDto dto)
    {
        if (id <= 0)
            throw new BadRequestException("Zone ID must be greater than zero.");

        var zone = await zoneRepository.GetZoneById(id)
            ?? throw new NotFoundException($"Zone with ID {id} was not found.");

        var validationResult = await updateZoneValidator.ValidateAsync(dto);
        if (!validationResult.IsValid)
        {
            var errors = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
            throw new BadRequestException(errors);
        }

        if (dto.RadiusMeters > 50000)
            throw new BadRequestException("RadiusMeters cannot exceed 50000 meters.");

        if (dto.Type == ZoneType.Delivery)
        {
            if (!dto.CustomerId.HasValue || dto.CustomerId.Value <= 0)
                throw new BadRequestException("CustomerId is required for Delivery zones.");

            if (dto.CustomerId.Value != zone.CustomerId)
            {
                var customerExists = await zoneRepository.CustomerExists(dto.CustomerId.Value);
                if (!customerExists)
                    throw new NotFoundException($"Customer with ID {dto.CustomerId.Value} was not found.");
            }
        }
        else
        {
            dto.CustomerId = null;
        }

        zone.MapTo(dto);
        if (zone.Type != ZoneType.Delivery)
        {
            zone.CustomerId = null;
            zone.Customer = null;
        }

        await zoneRepository.UpdateZone(zone);

        var updatedWithCustomer = await zoneRepository.GetZoneById(zone.Id) ?? zone;
        return updatedWithCustomer.ToDto();
    }

    public async Task DeleteZone(int id)
    {
        if (id <= 0)
            throw new BadRequestException("Zone ID must be greater than zero.");

        var zone = await zoneRepository.GetZoneById(id)
            ?? throw new NotFoundException($"Zone with ID {id} was not found.");

        var hasActiveTrips = await zoneRepository.HasActiveTrips(id);
        if (hasActiveTrips)
        {
            throw new ConflictException(
                $"Zone '{zone.Name}' cannot be deleted because it is used in active or planned trips.");
        }

        zone.IsDeleted = true;
        await zoneRepository.UpdateZone(zone);
    }
}