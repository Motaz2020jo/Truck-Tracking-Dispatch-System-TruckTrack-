using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;

namespace TruckTrack.Core.Repository
{
    public interface IAlertRepository
    {
        Task AddAlertAsync(Alert alert, CancellationToken cancellationToken = default);
        Task<bool> HasRecentOpenAlertAsync(int tripId, AlertType alertType, CancellationToken cancellationToken = default);
        Task<Alert?> GetAlertByIdAsync(int alertId, CancellationToken cancellationToken = default);
        Task SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Alert>> GetAlertsAsync(AlertStatus? status = null, int? tripId = null, CancellationToken cancellationToken = default);
    }
}
