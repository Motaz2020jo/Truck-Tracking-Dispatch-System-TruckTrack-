using FluentValidation;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Service;
using TruckTrack.Core.Storage;

namespace TruckTrack.Infra.Service
{
    public class TruckService(
        ITruckRepository truckRepository,
        IImageService imageService,
        IValidator<CreateTruckDto> createTruckValidator,
        IValidator<UpdateTruckDto> updateTruckValidator) : ITruckService
    {
        // Validate optional status filter and return a paginated list of trucks
        public async Task<PagedResultDto<TruckResponseDto>> GetAllTrucks(TruckQueryParameters query, CancellationToken cancellationToken = default)
        {
            // Ensure RawStatus maps to a defined TruckStatus enum value when provided
            if (!string.IsNullOrWhiteSpace(query.RawStatus))
            {
                if (!Enum.TryParse<TruckStatus>(query.RawStatus, true, out var status) ||
                    !Enum.IsDefined(typeof(TruckStatus), status))
                {
                    throw new BadRequestException(
                        $"Invalid truck status filter value: '{query.RawStatus}'.");
                }
            }

            var (items, totalCount) = await truckRepository.GetPagedTrucks(query, cancellationToken);

            return new PagedResultDto<TruckResponseDto>
            {
                Items = items.Select(t => t.ToDto()).ToList(),
                TotalCount = totalCount,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            };
        }

        // Retrieve a single truck by ID and throw NotFoundException if missing
        public async Task<TruckResponseDto> GetTruckById(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0)
                throw new BadRequestException("Truck ID must be greater than zero.");

            var truck = await truckRepository.GetTruckById(id, cancellationToken)
                ?? throw new NotFoundException($"Truck with ID {id} was not found.");

            return truck.ToDto();
        }

        // Validate input, check duplicate plate numbers, save optional photo, and create a truck
        public async Task<TruckResponseDto> CreateTruck(CreateTruckDto dto, CancellationToken cancellationToken = default)
        {
            var validationResult = await createTruckValidator.ValidateAsync(dto, cancellationToken);
            if (!validationResult.IsValid)
            {
                var errors = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new BadRequestException(errors);
            }

            // Normalize text fields before business checks and persistence
            var normalizedPlate = (dto.PlateNumber ?? string.Empty).Trim();
            var normalizedModel = (dto.Model ?? string.Empty).Trim();

            if (dto.Status is null)
                throw new BadRequestException("Truck status is required.");

            // Require a photo when creating a truck with Available status
            if (dto.Status.Value == TruckStatus.Available
                && dto.Photo is not { Length: > 0 })
                throw new BadRequestException("Photo is required when truck status is Available.");

            // Prevent duplicate plate numbers regardless of casing or surrounding spaces
            var existingTrucks = await truckRepository.GetAllTrucks(cancellationToken);
            var isDuplicate = existingTrucks.Any(t =>
                string.Equals(t.PlateNumber.Trim(), normalizedPlate, StringComparison.OrdinalIgnoreCase));

            if (isDuplicate)
                throw new ConflictException($"A truck with plate number '{normalizedPlate}' already exists.");

            var truck = dto.ToEntity();
            truck.PlateNumber = normalizedPlate;
            truck.Model = normalizedModel;
            truck.Status = dto.Status.Value;

            // Save uploaded image if provided
            if (dto.Photo is { Length: > 0 })
            {
                await using var stream = dto.Photo.OpenReadStream();
                truck.PhotoUrl = await imageService.SaveTruckImageAsync(
                    stream,
                    dto.Photo.FileName,
                    dto.Photo.Length);
            }

            var created = await truckRepository.CreateTruck(truck, cancellationToken);
            return created.ToDto();
        }

        // Validate and update an existing truck, preserving or replacing its photo safely
        public async Task<TruckResponseDto> UpdateTruck(int id, UpdateTruckDto dto, CancellationToken cancellationToken = default)
        {
            if (id <= 0)
                throw new BadRequestException("Truck ID must be greater than zero.");

            var truck = await truckRepository.GetTruckById(id, cancellationToken)
                ?? throw new NotFoundException($"Truck with ID {id} was not found.");

            var validationResult = await updateTruckValidator.ValidateAsync(dto, cancellationToken);
            if (!validationResult.IsValid)
            {
                var errors = string.Join(" ", validationResult.Errors.Select(e => e.ErrorMessage));
                throw new BadRequestException(errors);
            }

            if (dto.Status is null)
                throw new BadRequestException("Truck status is required.");

            var normalizedPlate = (dto.PlateNumber ?? string.Empty).Trim();
            var normalizedModel = (dto.Model ?? string.Empty).Trim();

            // Allow Available status if a new photo is uploaded or an existing photo is already stored
            if (dto.Status.Value == TruckStatus.Available
                && dto.Photo is not { Length: > 0 }
                && string.IsNullOrWhiteSpace(truck.PhotoUrl))
                throw new BadRequestException("Photo is required when truck status is Available.");

            // Check plate uniqueness across all other trucks
            var existingTrucks = await truckRepository.GetAllTrucks(cancellationToken);
            var isDuplicate = existingTrucks.Any(t =>
                t.Id != id &&
                string.Equals(t.PlateNumber.Trim(), normalizedPlate, StringComparison.OrdinalIgnoreCase));

            if (isDuplicate)
                throw new ConflictException($"A truck with plate number '{normalizedPlate}' already exists.");

            var oldPhotoUrl = truck.PhotoUrl;

            truck.MapTo(dto);
            truck.PlateNumber = normalizedPlate;
            truck.Model = normalizedModel;
            truck.Status = dto.Status.Value;

            // Upload new photo if supplied; otherwise keep the existing photo URL
            if (dto.Photo is { Length: > 0 })
            {
                await using var stream = dto.Photo.OpenReadStream();
                truck.PhotoUrl = await imageService.SaveTruckImageAsync(
                    stream,
                    dto.Photo.FileName,
                    dto.Photo.Length);
            }
            else if (!string.IsNullOrWhiteSpace(oldPhotoUrl))
            {
                truck.PhotoUrl = oldPhotoUrl;
            }

            var updated = await truckRepository.UpdateTruck(truck, cancellationToken)
                ?? throw new NotFoundException($"Truck with ID {id} was not found.");

            // Remove old image file only after a new image is saved and database update succeeds
            if (dto.Photo is { Length: > 0 }
                && !string.IsNullOrWhiteSpace(oldPhotoUrl)
                && oldPhotoUrl != updated.PhotoUrl)
            {
                imageService.DeleteTruckImage(oldPhotoUrl);
            }

            return updated.ToDto();
        }

        // Delete a truck by ID and clean up its associated photo file if present
        public async Task<bool> DeleteTruck(int id, CancellationToken cancellationToken = default)
        {
            if (id <= 0)
                throw new BadRequestException("Truck ID must be greater than zero.");

            var truck = await truckRepository.GetTruckById(id, cancellationToken)
                ?? throw new NotFoundException($"Truck with ID {id} was not found.");

            var hasTrips = await truckRepository.HasTripsAsync(truck.Id);
            if (hasTrips)
                throw new ConflictException($"Truck '{truck.PlateNumber}' cannot be deleted because it is associated with existing trips.");

            var deleted = await truckRepository.DeleteTruck(truck.Id, cancellationToken);
            if (!deleted)
                throw new InvalidOperationException($"Failed to delete truck with ID {truck.Id}.");

            // Delete stored image file only after database deletion succeeds
            if (deleted && !string.IsNullOrWhiteSpace(truck.PhotoUrl))
            {
                imageService.DeleteTruckImage(truck.PhotoUrl);
            }

            return deleted;
        }
    }
}