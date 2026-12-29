using System;
using System.Collections.Generic;
using System.Text;
using TruckTrack.Core.DTOs.LocationPings;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings
{
    public static class LocationPingMappings
    {
        public static LocationPing ToLocationPingEntity(this CreateLocationPingDto dto, int tripId)
        {
            return new LocationPing() { TripId = tripId , Latitude = dto.Latitude, Longitude = dto.Longitude, SpeedKmh = dto.SpeedKmh, RecordedAt = DateTime.UtcNow};
        }

        public static LocationPingResponseDto ToLocationPingResponseDto(this LocationPing locationPing)
        {
            return new LocationPingResponseDto() {TripId = locationPing.TripId,Latitude = locationPing.Latitude,Longitude = locationPing.Longitude,SpeedKmh = locationPing.SpeedKmh,RecordedAt = locationPing.RecordedAt};
        }
    }
}
