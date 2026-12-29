using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Mappings
{
    public static class AlertMappings
    {
        public static AlertResponseDto ToAlertResponseDto(this Alert alert)
        {
            return new AlertResponseDto
            {
                AlertId = alert.Id,
                TripId = alert.TripId,
                TripReference = alert.Trip?.Reference,
                TruckPlateNumber = alert.Trip?.Truck?.PlateNumber,
                DriverName = alert.Trip?.Driver?.FullName,
                Type = alert.Type,
                Status = alert.Status,
                Message = alert.Message,
                Latitude = alert.Latitude,
                Longitude = alert.Longitude,
                CreatedAt = alert.CreatedAt,
                HandledByName = alert.HandledBy?.FullName,
                ResolutionNote = alert.ResolutionNote
            };
        }
    }
}