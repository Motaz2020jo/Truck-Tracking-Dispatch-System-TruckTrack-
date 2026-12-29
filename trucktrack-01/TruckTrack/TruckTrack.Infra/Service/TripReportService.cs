using TruckTrack.Core.DTOs.Reports;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Repositry;
using TruckTrack.Core.Service;
using TruckTrack.Core.Utilities;

namespace TruckTrack.Infra.Service
{
    public class TripReportService(ITripRepository tripRepository, ILocationPingRepository locationPingRepository) : ITripReportService
    {
        public async Task<List<TripReportDto>> GetTripsReportAsync(DateTime? fromDate, DateTime? toDate, CancellationToken cancellationToken = default)
        {
            if (fromDate.HasValue != toDate.HasValue)
            {
                throw new BadRequestException("Both From date and To date must be provided together.");
            }

            if (fromDate.HasValue && fromDate.Value > toDate!.Value)
            {
                throw new BadRequestException("From date cannot be later than To date.");
            }

            var trips = await tripRepository.GetTripsForReportAsync(fromDate, toDate, cancellationToken);
            if(trips.Count == 0)
            {
                return trips;
            }

            var tripIds = trips.Select(t => t.TripId).ToList();
            var locationPings = await locationPingRepository.GetLocationPingsForTripsAsync(tripIds, cancellationToken);
            var pingsByTrip = locationPings.GroupBy(p => p.TripId);

            foreach (var trip in trips)
            {
                var tripPings = pingsByTrip.FirstOrDefault(g => g.Key == trip.TripId);
                if(tripPings is null)
                {
                    trip.DistanceKm = null;
                    continue;
                }

                if (tripPings.Count() < 2)
                {
                    trip.DistanceKm = null;
                    continue;
                }

                double totalDistance = 0;
                GeoLocation? previousPoint = null;

                foreach (var ping in tripPings)
                {
                    var currentPoint = new GeoLocation
                    {
                        Latitude = ping.Latitude,
                        Longitude = ping.Longitude
                    };

                    if (previousPoint is not null)
                    {
                        totalDistance += GeoDistanceCalculator.CalculateDistance(previousPoint,currentPoint);
                    }

                    previousPoint = currentPoint;
                }

                trip.DistanceKm = totalDistance / 1000;
            }
            return trips;
        }
    }
}
