using System.Security.Cryptography;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Enums;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Service;
using TruckTrack.Core.Storage;

namespace TruckTrack.Infra.Service;

public class TripService : ITripService
{
    private readonly ITripRepository _tripRepository;
    private readonly IImageService _imageService;
    private readonly INotificationService _notificationService;
    private readonly IPodVerificationQueue _podVerificationQueue;
    private readonly IEmailService _emailService;

    public TripService(
        ITripRepository tripRepository,
        IImageService imageService,
        INotificationService notificationService,
        IPodVerificationQueue podVerificationQueue,
        IEmailService emailService)
    {
        _tripRepository = tripRepository;
        _imageService = imageService;
        _notificationService = notificationService;
        _podVerificationQueue = podVerificationQueue;
        _emailService = emailService;
    }

    public async Task<TripResponseDto> CreateTripAsync(CreateTripRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedReference = request.Reference.Trim();

        if (await _tripRepository.ReferenceExistsAsync(normalizedReference, cancellationToken))
            throw new ConflictException($"A trip with reference '{normalizedReference}' already exists.");

        var customer = await _tripRepository.GetCustomerByIdAsync(request.CustomerId, cancellationToken);
        if (customer is null || !customer.IsActive)
            throw new BadRequestException("Selected customer does not exist or is inactive.");

        var requestedZoneIds = request.Stops.Select(s => s.ZoneId).Distinct().ToList();
        var zones = await _tripRepository.GetZonesByIdsAsync(requestedZoneIds, cancellationToken);

        if (zones.Count != requestedZoneIds.Count)
            throw new BadRequestException("One or more specified zones do not exist.");

        var stopZones = request.Stops.Select(s => zones[s.ZoneId]).ToList();

        if (stopZones.Any(z => z.Type == ZoneType.Restricted))
            throw new BadRequestException("Restricted zones cannot be added as trip stops.");

        var deliveryZones = stopZones.Where(z => z.Type == ZoneType.Delivery).ToList();
        if (deliveryZones.Count == 0)
            throw new BadRequestException("A trip must include at least one Delivery stop.");

        if (deliveryZones.Any(z => z.CustomerId != customer.Id))
            throw new BadRequestException("All Delivery stops must belong to the selected customer.");

        var tripCustomerName = !string.IsNullOrWhiteSpace(request.CustomerName) ? request.CustomerName.Trim() : customer.Name;
        var tripCustomerPhone = !string.IsNullOrWhiteSpace(request.CustomerPhone) ? request.CustomerPhone.Trim() : customer.Phone;
        var tripCustomerEmail = !string.IsNullOrWhiteSpace(request.CustomerEmail) ? request.CustomerEmail.Trim() : customer.Email;

        var trip = new Trip
        {
            Reference = normalizedReference,
            CustomerId = customer.Id,
            CustomerName = tripCustomerName,
            CustomerPhone = tripCustomerPhone,
            CustomerEmail = tripCustomerEmail,
            PlannedStart = EnsureUtc(request.PlannedStart),
            ExpectedArrival = EnsureUtc(request.ExpectedArrival),
            Status = TripStatus.Planned,
            TrackingToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant(),
            Stops = request.Stops
                .OrderBy(s => s.Sequence)
                .Select(s => new TripStop
                {
                    ZoneId = s.ZoneId,
                    Sequence = s.Sequence
                })
                .ToList()
        };

        await _tripRepository.AddAsync(trip, cancellationToken);
        await _tripRepository.SaveChangesAsync(cancellationToken);

        return trip.ToResponseDto(zones);
    }

    public async Task<TripResponseDto> AssignTripAsync(int tripId, AssignTripRequestDto request, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.Status != TripStatus.Planned)
            throw new BadRequestException($"Cannot assign resources to a trip with status '{trip.Status}'.");

        var truck = await _tripRepository.GetTruckByIdAsync(request.TruckId, cancellationToken);
        if (truck is null)
            throw new NotFoundException($"Truck with ID {request.TruckId} was not found.");

        if (truck.Status != TruckStatus.Available)
            throw new BadRequestException($"Truck '{truck.PlateNumber}' is not available (current status: {truck.Status}).");

        var driver = await _tripRepository.GetDriverWithRoleByIdAsync(request.DriverId, cancellationToken);
        if (driver is null)
            throw new NotFoundException($"Driver with ID {request.DriverId} was not found.");

        if (!string.Equals(driver.Role?.Name, "Driver", StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("The selected user does not have the Driver role.");

        if (!driver.IsActive)
            throw new BadRequestException($"Driver '{driver.FullName}' is inactive.");

        if (driver.LicenceExpiry.HasValue && driver.LicenceExpiry.Value <= DateTime.UtcNow)
            throw new BadRequestException($"Driver '{driver.FullName}' has an expired driving licence.");

        var truckConflict = await _tripRepository.HasActiveOrOverlappingTruckTripAsync(
            truck.Id, trip.Id, trip.PlannedStart, trip.ExpectedArrival, cancellationToken);

        if (truckConflict)
            throw new ConflictException($"Truck '{truck.PlateNumber}' is already assigned to another active or overlapping trip.");

        var driverConflict = await _tripRepository.HasActiveOrOverlappingDriverTripAsync(
            driver.Id, trip.Id, trip.PlannedStart, trip.ExpectedArrival, cancellationToken);

        if (driverConflict)
            throw new ConflictException($"Driver '{driver.FullName}' is already assigned to another active or overlapping trip.");

        trip.TruckId = truck.Id;
        trip.Truck = truck;
        trip.DriverId = driver.Id;
        trip.Driver = driver;

        await _tripRepository.SaveChangesAsync(cancellationToken);
        await _notificationService.NotifyTripAssignedAsync(trip, cancellationToken);

        return trip.ToResponseDto();
    }

    public async Task<TripResponseDto> DispatchTripAsync(int tripId, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.Status != TripStatus.Planned)
            throw new BadRequestException(
                $"Cannot dispatch trip in '{trip.Status}' status. Only 'Planned' trips can be dispatched.");

        if (!trip.TruckId.HasValue || !trip.DriverId.HasValue || trip.Truck is null || trip.Driver is null)
            throw new BadRequestException("Both a truck and a driver must be assigned before dispatching the trip.");

        if (!trip.Driver.IsActive)
            throw new BadRequestException($"Driver '{trip.Driver.FullName}' is inactive.");

        if (trip.Driver.LicenceExpiry.HasValue && trip.Driver.LicenceExpiry.Value <= DateTime.UtcNow)
            throw new BadRequestException($"Driver '{trip.Driver.FullName}' has an expired driving licence.");

        if (trip.Truck.Status != TruckStatus.Available)
            throw new BadRequestException(
                $"Truck '{trip.Truck.PlateNumber}' is not available (current status: {trip.Truck.Status}).");

        var truckConflict = await _tripRepository.HasActiveTruckTripAsync(
            trip.TruckId.Value, trip.Id, cancellationToken);

        if (truckConflict)
            throw new ConflictException(
                $"Truck '{trip.Truck.PlateNumber}' is already engaged in another active trip.");

        var driverConflict = await _tripRepository.HasActiveDriverTripAsync(
            trip.DriverId.Value, trip.Id, cancellationToken);

        if (driverConflict)
            throw new ConflictException(
                $"Driver '{trip.Driver.FullName}' is already engaged in another active trip.");

        trip.Status = TripStatus.Dispatched;

        await _tripRepository.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyTripDispatchedAsync(trip, cancellationToken);

        return trip.ToResponseDto();
    }

    public async Task<TripResponseDto> CloseTripAsync(int tripId, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.Status != TripStatus.Delivered)
            throw new BadRequestException(
                $"Cannot close trip in '{trip.Status}' status. Only 'Delivered' trips can be closed.");

        trip.Status = TripStatus.Completed;
        trip.CompletedAt = DateTime.UtcNow;

        if (trip.Truck is not null)
        {
            trip.Truck.Status = TruckStatus.Available;
        }

        await _tripRepository.SaveChangesAsync(cancellationToken);

        return trip.ToResponseDto();
    }

    public async Task<TripResponseDto> CancelTripAsync(
        int tripId,
        CancelTripRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.Status != TripStatus.Planned && trip.Status != TripStatus.Dispatched)
            throw new BadRequestException(
                $"Cannot cancel trip in '{trip.Status}' status. Only 'Planned' or 'Dispatched' trips can be cancelled.");

        trip.Status = TripStatus.Cancelled;
        trip.CancelReason = request.CancelReason.Trim();

        await _tripRepository.SaveChangesAsync(cancellationToken);

        if (trip.DriverId.HasValue)
        {
            await _notificationService.NotifyTripCancelledAsync(trip, cancellationToken);
        }

        return trip.ToResponseDto();
    }

    public async Task<List<ActiveTruckLocationDto>> GetInTransitTruckLocationsAsync(CancellationToken cancellationToken = default)
    {
        return await _tripRepository.GetInTransitTruckLocationsAsync(cancellationToken);
    }

    public async Task<PagedResultDto<TripResponseDto>> GetTripsAsync(
    GetTripsQueryDto queryDto,
    CancellationToken cancellationToken = default)
    {
        var (trips, totalCount) = await _tripRepository.GetPagedTripsAsync(queryDto, cancellationToken);

        return new PagedResultDto<TripResponseDto>
        {
            Items = trips.Select(t => t.ToResponseDto()).ToList(),
            PageNumber = queryDto.PageNumber,
            PageSize = queryDto.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IReadOnlyList<TripResponseDto>> GetMyTripsAsync(
    int driverId,
    TripStatus? status = null,
    CancellationToken cancellationToken = default)
    {
        var trips = await _tripRepository.GetTripsByDriverIdAsync(driverId, status, cancellationToken);
        return trips.Select(t => t.ToResponseDto()).ToList();
    }

    public async Task<TripResponseDto> StartTripAsync(
        int tripId,
        int driverId,
        CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new ForbiddenException("You are not authorized to start a trip assigned to another driver.");

        if (trip.Status != TripStatus.Dispatched)
            throw new BadRequestException(
                $"Cannot start trip in '{trip.Status}' status. Only 'Dispatched' trips can be started.");

        if (!trip.TruckId.HasValue || trip.Truck is null)
            throw new BadRequestException("No truck is assigned to this trip.");

        if (trip.Driver is null || !trip.Driver.IsActive)
            throw new BadRequestException("Your driver account is inactive.");

        if (trip.Driver.LicenceExpiry.HasValue && trip.Driver.LicenceExpiry.Value <= DateTime.UtcNow)
            throw new BadRequestException("Cannot start trip because your driving licence has expired.");

        if (trip.Truck.Status != TruckStatus.Available)
            throw new BadRequestException(
                $"Assigned truck '{trip.Truck.PlateNumber}' is not available (current status: {trip.Truck.Status}).");

        var truckInTransit = await _tripRepository.HasInTransitTruckTripAsync(
            trip.TruckId.Value, trip.Id, cancellationToken);

        if (truckInTransit)
            throw new ConflictException(
                $"Truck '{trip.Truck.PlateNumber}' is already in transit on another trip.");

        var driverInTransit = await _tripRepository.HasInTransitDriverTripAsync(
            driverId, trip.Id, cancellationToken);

        if (driverInTransit)
            throw new ConflictException("You already have another trip currently in transit.");

        trip.Status = TripStatus.InTransit;
        trip.StartedAt = DateTime.UtcNow;
        trip.Truck.Status = TruckStatus.OnTrip;

        await _tripRepository.SaveChangesAsync(cancellationToken);

        await _notificationService.NotifyTripStartedAsync(trip, cancellationToken);

        return trip.ToResponseDto();
    }

    public async Task<TripResponseDto> RecordProofOfDeliveryAsync(
     int tripId,
     int stopId,
     int driverId,
     RecordPodRequestDto request,
     CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new ForbiddenException("You are not authorized to record proof of delivery for a trip assigned to another driver.");

        if (trip.Status != TripStatus.InTransit)
            throw new BadRequestException(
                $"Cannot record proof of delivery for a trip in '{trip.Status}' status. Trip must be 'InTransit'.");

        var stop = trip.Stops.FirstOrDefault(s => s.Id == stopId);
        if (stop is null)
            throw new NotFoundException($"Stop with ID {stopId} was not found on trip {tripId}.");

        if (stop.Zone.Type != ZoneType.Delivery)
            throw new BadRequestException("Proof of delivery can only be recorded for Delivery stops.");

        if (!string.IsNullOrWhiteSpace(stop.PodPhotoUrl) || !string.IsNullOrWhiteSpace(stop.ReceiverName))
            throw new BadRequestException("Proof of delivery has already been recorded for this stop.");

        if (stop.ArrivedAt is null)
            throw new BadRequestException("Cannot record proof of delivery before arrival at this stop has been recorded.");

        // Ensure any earlier Warehouse stop has recorded arrival before delivering
        var earlierUnvisitedWarehouse = trip.Stops
            .Where(s => s.Zone.Type == ZoneType.Warehouse &&
                        s.Sequence < stop.Sequence &&
                        s.ArrivedAt is null)
            .OrderBy(s => s.Sequence)
            .FirstOrDefault();

        if (earlierUnvisitedWarehouse is not null)
            throw new BadRequestException(
                $"Cannot record proof of delivery before arrival at warehouse stop #{earlierUnvisitedWarehouse.Sequence} ({earlierUnvisitedWarehouse.Zone.Name}) has been recorded.");

        // Enforce sequential POD completion across earlier Delivery stops
        var earlierPendingDelivery = trip.Stops
            .Where(s => s.Zone.Type == ZoneType.Delivery &&
                        s.Sequence < stop.Sequence &&
                        (string.IsNullOrWhiteSpace(s.PodPhotoUrl) || string.IsNullOrWhiteSpace(s.ReceiverName)))
            .OrderBy(s => s.Sequence)
            .FirstOrDefault();

        if (earlierPendingDelivery is not null)
            throw new BadRequestException(
                $"Previous delivery stop #{earlierPendingDelivery.Sequence} ({earlierPendingDelivery.Zone.Name}) must be completed in sequence first.");

        if (request.Photo is null || request.Photo.Length == 0)
            throw new BadRequestException("Proof of delivery photo is required.");

        await using var stream = request.Photo.OpenReadStream();
        var photoUrl = await _imageService.SavePodImageAsync(
            stream,
            request.Photo.FileName,
            request.Photo.Length,
            cancellationToken);

        try
        {
            stop.ReceiverName = request.ReceiverName.Trim();
            stop.PodPhotoUrl = photoUrl;

            var allDeliveryStopsCompleted = trip.Stops
                .Where(s => s.Zone.Type == ZoneType.Delivery)
                .All(s => !string.IsNullOrWhiteSpace(s.ReceiverName) && !string.IsNullOrWhiteSpace(s.PodPhotoUrl));

            var tripJustDelivered = false;
            if (allDeliveryStopsCompleted)
            {
                trip.Status = TripStatus.Delivered;
                trip.DeliveredAt = DateTime.UtcNow;
                tripJustDelivered = true;
            }

            stop.LatestPodAttemptNumber = Math.Max(1, stop.LatestPodAttemptNumber + 1);
            stop.PodVerificationStatus = PodVerificationStatus.Pending;
            stop.PodVerificationNotes = null;
            stop.PodVerifiedAt = null;
            stop.PodReuploadRequestedAt = null;

            var history = new PodUploadHistory
            {
                TripStop = stop,
                AttemptNumber = stop.LatestPodAttemptNumber,
                PhotoUrl = photoUrl,
                SubmittedReceiverName = stop.ReceiverName,
                UploadedByUserId = driverId,
                UploadedAt = DateTime.UtcNow,
                VerificationStatus = PodVerificationStatus.Pending
            };
            await _tripRepository.AddPodUploadHistoryAsync(history, cancellationToken);

            await _tripRepository.SaveChangesAsync(cancellationToken);
            _podVerificationQueue.TryEnqueue(new PodVerificationJob(history.Id));

            if (tripJustDelivered)
            {
                await _notificationService.NotifyTripDeliveredAsync(trip, cancellationToken);
            }
        }
        catch
        {
            _imageService.DeletePodImage(photoUrl);
            throw;
        }

        return trip.ToResponseDto();
    }

    public async Task<PublicTripTrackingDto> GetPublicTrackingAsync(
    string trackingToken,
    CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(trackingToken))
            throw new NotFoundException("Tracking link is invalid.");

        var normalizedToken = trackingToken.Trim().ToLowerInvariant();
        var trip = await _tripRepository.GetTripByTrackingTokenAsync(normalizedToken, cancellationToken);

        if (trip is null)
            throw new NotFoundException("Tracking link was not found.");

        if (trip.Status == TripStatus.Completed &&
            trip.CompletedAt.HasValue &&
            DateTime.UtcNow > trip.CompletedAt.Value.AddHours(24))
        {
            throw new GoneException("This tracking link has expired (more than 24 hours since trip completion).");
        }

        var lastPing = trip.LocationPings
            .OrderByDescending(p => p.RecordedAt)
            .FirstOrDefault();

        return new PublicTripTrackingDto
        {
            Reference = trip.Reference,
            Status = trip.Status.ToString(),
            ExpectedArrival = trip.ExpectedArrival,
            LastPosition = lastPing is null
                ? null
                : new PublicTruckPositionDto
                {
                    Latitude = lastPing.Latitude,
                    Longitude = lastPing.Longitude,
                    RecordedAt = lastPing.RecordedAt
                },
            Stops = trip.Stops
                .OrderBy(s => s.Sequence)
                .Select(s => new PublicTripStopDto
                {
                    Sequence = s.Sequence,
                    ZoneName = s.Zone?.Name ?? string.Empty,
                    ZoneType = s.Zone?.Type.ToString() ?? string.Empty,
                    Latitude = s.Zone?.Latitude ?? 0,
                    Longitude = s.Zone?.Longitude ?? 0,
                    ArrivedAt = s.ArrivedAt
                })
                .ToList()
        };
    }

    private static DateTime EnsureUtc(DateTime dateTime) => dateTime.Kind switch
    {
        DateTimeKind.Utc => dateTime,
        DateTimeKind.Local => dateTime.ToUniversalTime(),
        _ => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)
    };

    // Retrieve trip details after verifying existence and ensuring drivers only access their own trips
    public async Task<TripDetailsResponseDto> GetTripDetailsAsync(int tripId,int currentUserId, string currentUserRole, CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripPageDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        // Restrict Driver role access to trips assigned to the current driver
        var isDriver = string.Equals(currentUserRole, "Driver", StringComparison.OrdinalIgnoreCase);
        if (isDriver && trip.DriverId != currentUserId)
            throw new ForbiddenException("You are not authorized to view details of a trip assigned to another driver.");

        return trip.ToDetailsResponseDto(includePodHistory: !isDriver);
    }

    public async Task<TripResponseDto> ReuploadProofOfDeliveryAsync(
    int tripId,
    int stopId,
    int driverId,
    RecordPodRequestDto request,
    CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.DriverId != driverId)
            throw new ForbiddenException("You are not authorized to update proof of delivery for another driver's trip.");

        if (trip.Status != TripStatus.InTransit && trip.Status != TripStatus.Delivered)
            throw new BadRequestException(
                $"Cannot re-upload proof of delivery while trip is '{trip.Status}'. Allowed only for 'InTransit' or 'Delivered' trips.");

        var stop = trip.Stops.FirstOrDefault(s => s.Id == stopId);
        if (stop is null)
            throw new NotFoundException($"Stop with ID {stopId} was not found on trip {tripId}.");

        if (stop.Zone.Type != ZoneType.Delivery)
            throw new BadRequestException("Proof of delivery can only be re-uploaded for Delivery stops.");

        if (!stop.PodReuploadRequestedAt.HasValue)
            throw new BadRequestException("Re-upload has not been requested by an admin or dispatcher for this stop.");

        if (request.Photo is null || request.Photo.Length == 0)
            throw new BadRequestException("Proof of delivery photo is required.");

        await using var stream = request.Photo.OpenReadStream();
        var newPhotoUrl = await _imageService.SavePodImageAsync(
            stream,
            request.Photo.FileName,
            request.Photo.Length,
            cancellationToken);

        PodUploadHistory newHistory;
        try
        {
            // Previous photo file and history row remain archived for audit purposes
            var nextAttempt = stop.PodUploadHistories.Any()
                ? stop.PodUploadHistories.Max(h => h.AttemptNumber) + 1
                : stop.LatestPodAttemptNumber + 1;

            stop.ReceiverName = request.ReceiverName.Trim();
            stop.PodPhotoUrl = newPhotoUrl;
            stop.LatestPodAttemptNumber = nextAttempt;
            stop.PodVerificationStatus = PodVerificationStatus.Pending;
            stop.PodVerificationNotes = null;
            stop.PodVerifiedAt = null;
            stop.PodReuploadRequestedAt = null;

            newHistory = new PodUploadHistory
            {
                TripStopId = stop.Id,
                AttemptNumber = nextAttempt,
                PhotoUrl = newPhotoUrl,
                SubmittedReceiverName = stop.ReceiverName,
                UploadedByUserId = driverId,
                UploadedAt = DateTime.UtcNow,
                VerificationStatus = PodVerificationStatus.Pending
            };

            await _tripRepository.AddPodUploadHistoryAsync(newHistory, cancellationToken);
            await _tripRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            _imageService.DeletePodImage(newPhotoUrl);
            throw;
        }

        _podVerificationQueue.TryEnqueue(new PodVerificationJob(newHistory.Id));
        return trip.ToResponseDto();
    }

    public async Task<TripResponseDto> ReverifyPodAsync(
        int tripId,
        int stopId,
        CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        var stop = trip.Stops.FirstOrDefault(s => s.Id == stopId);
        if (stop is null)
            throw new NotFoundException($"Stop with ID {stopId} was not found on trip {tripId}.");

        var latestHistory = stop.PodUploadHistories
            .OrderByDescending(h => h.AttemptNumber)
            .FirstOrDefault();

        if (latestHistory is null)
            throw new BadRequestException("No proof of delivery photo has been uploaded for this stop yet.");

        if (latestHistory.VerificationStatus == PodVerificationStatus.Pending)
            throw new ConflictException("Verification is already in progress for the latest POD upload.");

        latestHistory.VerificationStatus = PodVerificationStatus.Pending;
        latestHistory.VerificationReasonsJson = null;
        latestHistory.VerifiedAt = null;

        stop.PodVerificationStatus = PodVerificationStatus.Pending;
        stop.PodVerificationNotes = null;
        stop.PodVerifiedAt = null;

        await _tripRepository.SaveChangesAsync(cancellationToken);
        _podVerificationQueue.TryEnqueue(new PodVerificationJob(latestHistory.Id));

        return trip.ToResponseDto();
    }

    public async Task<TripResponseDto> RequestPodReuploadAsync(
        int tripId,
        int stopId,
        int requestedByUserId,
        RequestPodReuploadDto request,
        CancellationToken cancellationToken = default)
    {
        var trip = await _tripRepository.GetTripWithDetailsByIdAsync(tripId, cancellationToken);
        if (trip is null)
            throw new NotFoundException($"Trip with ID {tripId} was not found.");

        if (trip.Status == TripStatus.Completed || trip.Status == TripStatus.Cancelled)
            throw new BadRequestException($"Cannot request a POD re-upload for a '{trip.Status}' trip.");

        if (trip.Driver is null)
            throw new BadRequestException("No driver is assigned to this trip.");

        var stop = trip.Stops.FirstOrDefault(s => s.Id == stopId);
        if (stop is null)
            throw new NotFoundException($"Stop with ID {stopId} was not found on trip {tripId}.");

        var latestHistory = stop.PodUploadHistories
            .OrderByDescending(h => h.AttemptNumber)
            .FirstOrDefault();

        if (latestHistory is null)
            throw new BadRequestException("No proof of delivery photo has been uploaded for this stop yet.");

        if (latestHistory.VerificationStatus == PodVerificationStatus.Pending)
            throw new ConflictException("Please wait for the current AI verification to complete before requesting a re-upload.");

        if (latestHistory.ReuploadRequestedAt.HasValue)
            throw new ConflictException("A re-upload has already been requested for the latest POD photo.");

        var now = DateTime.UtcNow;
        var trimmedNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        latestHistory.ReuploadRequestedAt = now;
        latestHistory.ReuploadRequestedByUserId = requestedByUserId;
        latestHistory.ReuploadRequestNote = trimmedNote;
        stop.PodReuploadRequestedAt = now;

        await _tripRepository.SaveChangesAsync(cancellationToken);

        await _emailService.SendPodReuploadRequestedEmailAsync(
            trip.Driver.Email,
            trip.Driver.FullName,
            trip.Reference,
            stop.Zone?.Name ?? $"Stop #{stop.Sequence}",
            trimmedNote,
            cancellationToken);

        await _notificationService.NotifyPodReuploadRequestedAsync(
            trip,
            stop,
            trimmedNote,
            cancellationToken);

        return trip.ToResponseDto();
    }
}