using TruckTrack.Core.DTOs.Alerts;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Service
{
    public interface IAlertService
    {
        Task ProcessLocationPingAsync(LocationPing locationPing, CancellationToken cancellationToken = default);
        Task AcknowledgeAlertAsync(int alertId, int dispatcherId, CancellationToken cancellationToken = default);
        Task ResolveAlertAsync(int alertId, ResolveAlertRequestDto dto, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<AlertResponseDto>> GetAlertsAsync(AlertStatus? status = null, int? tripId = null, CancellationToken cancellationToken = default);
    }
}
