using TruckTrack.Core.DTOs.Trucks;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings
{
    public static class ActiveTruckLocationMappings
    {
        public static ActiveTruckLocationDto ToActiveTruckLocationDto(this LocationPing locationPing,Trip trip)
        {
            return new ActiveTruckLocationDto
            {
                TripId = trip.Id,
                TruckId = trip.TruckId!.Value,
                TruckPlateNumber = trip.Truck!.PlateNumber,
                DriverId = trip.DriverId!.Value,
                DriverName = trip.Driver!.FullName,
                Latitude = locationPing.Latitude,
                Longitude = locationPing.Longitude,
                SpeedKmh = locationPing.SpeedKmh,
                LastUpdateTime = locationPing.RecordedAt
            };
        }
    }
}
