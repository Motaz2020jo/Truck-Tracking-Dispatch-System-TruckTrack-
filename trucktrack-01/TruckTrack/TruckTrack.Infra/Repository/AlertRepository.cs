using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Entities.Enums;
using TruckTrack.Core.Repository;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Repository
{
    public class AlertRepository(AppDbContext _context) : IAlertRepository
    {
        public async Task AddAlertAsync(Alert alert, CancellationToken cancellationToken = default)
        {
            await _context.Alerts.AddAsync(alert, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> HasRecentOpenAlertAsync(int tripId, AlertType alertType, CancellationToken cancellationToken = default)
        {
            return await _context.Alerts.AnyAsync(a => a.TripId == tripId && a.Type == alertType && a.Status == AlertStatus.Open && a.CreatedAt > DateTime.UtcNow.AddMinutes(-5), cancellationToken);
        }

        public async Task<Alert?> GetAlertByIdAsync(int alertId, CancellationToken cancellationToken = default)
        {
            return await _context.Alerts.FirstOrDefaultAsync(a => a.Id == alertId, cancellationToken);
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Alert>> GetAlertsAsync(AlertStatus? status = null, int? tripId = null, CancellationToken cancellationToken = default)
        {
            var query = _context.Alerts
                .AsNoTracking()
                .Include(a => a.Trip)
                    .ThenInclude(t => t.Truck)
                .Include(a => a.Trip)
                    .ThenInclude(t => t.Driver)
                .Include(a => a.HandledBy)
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(a => a.Status == status.Value);

            if (tripId.HasValue)
                query = query.Where(a => a.TripId == tripId.Value);

            return await query
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
