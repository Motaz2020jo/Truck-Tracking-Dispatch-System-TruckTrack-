using FluentValidation;
using Microsoft.Extensions.Logging;
using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Mappings;
using TruckTrack.Core.Repository;
using TruckTrack.Core.Repositry;
using TruckTrack.Core.Service;
using TruckTrack.Core.Utilities;

namespace TruckTrack.Infra.Service
{
    public class AlertService(
        IAlertRepository alertRepository,
        IZoneRepository zoneRepository,
        ITripRepository tripRepository,
        ILocationNotifier locationNotifier,
        INotificationService notificationService,
        IValidator<ResolveAlertRequestDto> validator,
        ILogger<AlertService> logger) : IAlertService
    {
        public async Task ProcessLocationPingAsync(LocationPing locationPing, CancellationToken cancellationToken = default)
        {
            if (locationPing is null)
            {
                throw new BadRequestException("Location ping cannot be null.");
            }

            if (locationPing.SpeedKmh > 90)
            {
                var hasRecentAlert = await alertRepository.HasRecentOpenAlertAsync(locationPing.TripId, AlertType.Speeding, cancellationToken);
                if (!hasRecentAlert)
                {
                    Alert alert = new Alert()
                    {
                        TripId = locationPing.TripId,
                        Type = AlertType.Speeding,
                        Message = $"Truck exceeded the speed limit. Current speed: {locationPing.SpeedKmh} km/h.",
                        Latitude = locationPing.Latitude,
                        Longitude = locationPing.Longitude,
                        CreatedAt = locationPing.RecordedAt,
                    };
                    await alertRepository.AddAlertAsync(alert, cancellationToken);
                    await NotifyDispatchersAsync(alert, cancellationToken);
                }
            }

            var restrictedZones = await zoneRepository.GetRestrictedZonesAsync(cancellationToken);
            GeoLocation geoLocation = new GeoLocation()
            {
                Latitude = locationPing.Latitude,
                Longitude = locationPing.Longitude,
            };

            bool isInsideRestrictedZone = false;
            foreach (var restrictedZone in restrictedZones)
            {
                GeoLocation zoneLocation = new GeoLocation()
                {
                    Latitude = restrictedZone.Latitude,
                    Longitude = restrictedZone.Longitude
                };
                double distance = GeoDistanceCalculator.CalculateDistance(geoLocation, zoneLocation);
                if (distance <= restrictedZone.RadiusMeters)
                {
                    isInsideRestrictedZone = true;
                    break;
                }
            }

            if (isInsideRestrictedZone)
            {
                var hasRecentAlert = await alertRepository.HasRecentOpenAlertAsync(locationPing.TripId, AlertType.RestrictedZone, cancellationToken);
                if (!hasRecentAlert)
                {
                    Alert alert = new Alert()
                    {
                        TripId = locationPing.TripId,
                        Type = AlertType.RestrictedZone,
                        Message = "Truck entered a restricted zone.",
                        Latitude = locationPing.Latitude,
                        Longitude = locationPing.Longitude,
                        CreatedAt = locationPing.RecordedAt,
                    };
                    await alertRepository.AddAlertAsync(alert, cancellationToken);
                    await NotifyDispatchersAsync(alert, cancellationToken);
                }
            }
        }

        private async Task NotifyDispatchersAsync(Alert alert, CancellationToken cancellationToken)
        {
            try
            {
                if (alert.Trip is null)
                {
                    var trip = await tripRepository.GetTripWithDetailsByIdAsync(alert.TripId, cancellationToken);
                    if (trip is not null)
                    {
                        alert.Trip = trip;
                    }
                }

                var tripReference = alert.Trip?.Reference ?? $"TRIP-{alert.TripId}";
                var alertResponseDto = alert.ToAlertResponseDto();

                await locationNotifier.SendAlertToDispatchersAsync(alertResponseDto, cancellationToken);
                await notificationService.NotifyNewAlertAsync(
                    alert.TripId,
                    tripReference,
                    alert.Type.ToString(),
                    alert.Message,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send alert {AlertId} for Trip {TripId} to dispatchers.", alert.Id, alert.TripId);
            }
        }

        public async Task AcknowledgeAlertAsync(int alertId, int dispatcherId, CancellationToken cancellationToken = default)
        {
            var alert = await alertRepository.GetAlertByIdAsync(alertId, cancellationToken);
            if (alert is null)
            {
                throw new NotFoundException("Alert not found.");
            }

            if (alert.Status == AlertStatus.Open)
            {
                alert.Status = AlertStatus.Acknowledged;
                alert.HandledById = dispatcherId;
                await alertRepository.SaveChangesAsync(cancellationToken);
            }
            else
            {
                throw new BadRequestException($"Cannot acknowledge alert with status {alert.Status}.");
            }
        }

        public async Task ResolveAlertAsync(int alertId, ResolveAlertRequestDto dto, CancellationToken cancellationToken = default)
        {
            await validator.ValidateAndThrowAsync(dto, cancellationToken);
            var alert = await alertRepository.GetAlertByIdAsync(alertId, cancellationToken);
            if (alert is null)
            {
                throw new NotFoundException("Alert not found.");
            }

            if (alert.Status == AlertStatus.Acknowledged)
            {
                alert.Status = AlertStatus.Resolved;
                alert.ResolutionNote = dto.Note;
                await alertRepository.SaveChangesAsync(cancellationToken);
            }
            else
            {
                throw new BadRequestException($"Cannot resolve alert with status {alert.Status}.");
            }
        }

        public async Task<IReadOnlyList<AlertResponseDto>> GetAlertsAsync(AlertStatus? status = null, int? tripId = null, CancellationToken cancellationToken = default)
        {
            var alerts = await alertRepository.GetAlertsAsync(status, tripId, cancellationToken);
            return alerts.Select(a => a.ToAlertResponseDto()).ToList();
        }
    }
}