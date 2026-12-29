using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.DTOs.Trips;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Service;

public interface ITripService
{
    Task<TripResponseDto> CreateTripAsync(CreateTripRequestDto request, CancellationToken cancellationToken = default);
    Task<TripResponseDto> AssignTripAsync(int tripId, AssignTripRequestDto request, CancellationToken cancellationToken = default);
    Task<TripResponseDto> DispatchTripAsync(int tripId, CancellationToken cancellationToken = default);
    Task<TripResponseDto> CloseTripAsync(int tripId, CancellationToken cancellationToken = default);
    Task<TripResponseDto> CancelTripAsync(int tripId, CancelTripRequestDto request, CancellationToken cancellationToken = default);
    Task<List<ActiveTruckLocationDto>> GetInTransitTruckLocationsAsync(CancellationToken cancellationToken = default);
    Task<PagedResultDto<TripResponseDto>> GetTripsAsync(
    GetTripsQueryDto queryDto,
    CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TripResponseDto>> GetMyTripsAsync(
    int driverId,
    TripStatus? status = null,
    CancellationToken cancellationToken = default);
    Task<TripResponseDto> StartTripAsync(
        int tripId,
        int driverId,
        CancellationToken cancellationToken = default);
    Task<TripResponseDto> RecordProofOfDeliveryAsync(
    int tripId,
    int stopId,
    int driverId,
    RecordPodRequestDto request,
    CancellationToken cancellationToken = default);

    Task<TripDetailsResponseDto> GetTripDetailsAsync(int tripId,int currentUserId, string currentUserRole, CancellationToken cancellationToken = default);
    Task<PublicTripTrackingDto> GetPublicTrackingAsync(string trackingToken, CancellationToken cancellationToken = default);
    Task<TripResponseDto> ReuploadProofOfDeliveryAsync(
    int tripId,
    int stopId,
    int driverId,
    RecordPodRequestDto request,
    CancellationToken cancellationToken = default);

    Task<TripResponseDto> ReverifyPodAsync(
        int tripId,
        int stopId,
        CancellationToken cancellationToken = default);

    Task<TripResponseDto> RequestPodReuploadAsync(
        int tripId,
        int stopId,
        int requestedByUserId,
        RequestPodReuploadDto request,
        CancellationToken cancellationToken = default);
}