using TruckTrack.Core.DTOs.LocationPings;
using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Repositry;
using TruckTrack.Core.Service;
using TruckTrack.Core.Utilities;

namespace TruckTrack.Infra.Service
{
    public class LocationPingService(
        ILocationPingRepository pingRepository,
        ITripRepository tripRepository,
        ILocationNotifier locationNotifier,
        IAlertService alertService,
        INotificationService notificationService) : ILocationPingService
    {
        public async Task ReceivePingAsync(int driverId, CreateLocationPingDto dto, CancellationToken cancellationToken = default)
        {
            var inTransitTrip = await tripRepository.GetInTransitTripByDriverIdAsync(driverId, cancellationToken);
            if (inTransitTrip is null)
            {
                throw new NotFoundException("No active trip found for this driver.");
            }

            LocationPing locationPing = dto.ToLocationPingEntity(inTransitTrip.Id);
            await pingRepository.AddLocationPingAsync(locationPing, cancellationToken);

            var pendingStops = (await tripRepository.GetPendingStopsWithZonesByTripIdAsync(inTransitTrip.Id, cancellationToken))
                .OrderBy(s => s.Sequence)
                .ThenBy(s => s.Id)
                .ToList();

            GeoLocation geoLocation = new GeoLocation()
            {
                Latitude = locationPing.Latitude,
                Longitude = locationPing.Longitude,
            };

            var arrivedStops = new List<TripStop>();

            foreach (var stop in pendingStops)
            {
                if (stop.ArrivedAt is not null)
                    continue;

                var zoneLocation = new GeoLocation
                {
                    Latitude = stop.Zone.Latitude,
                    Longitude = stop.Zone.Longitude,
                };

                double distance = GeoDistanceCalculator.CalculateDistance(geoLocation, zoneLocation);
                if (distance > stop.Zone.RadiusMeters)
                {
                    // Strict sequence: do not mark later stops arrived before earlier stops
                    break;
                }

                stop.ArrivedAt = locationPing.RecordedAt;
                arrivedStops.Add(stop);
            }

            await tripRepository.SaveChangesAsync(cancellationToken);

            foreach (var arrivedStop in arrivedStops)
            {
                await notificationService.NotifyStopArrivedAsync(
                    inTransitTrip.Id,
                    inTransitTrip.Reference,
                    arrivedStop.Zone.Name,
                    cancellationToken);
            }

            await alertService.ProcessLocationPingAsync(locationPing, cancellationToken);
            await locationNotifier.SendLocationPingToDispatchersAsync(locationPing.ToLocationPingResponseDto(), cancellationToken);
            var activeTruckLocation = locationPing.ToActiveTruckLocationDto(inTransitTrip);

            await locationNotifier.SendTruckLocationUpdateToDispatchersAsync(activeTruckLocation, cancellationToken);
        }
    }
}