using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository;

public interface INotificationRepository
{
    Task<List<Notification>> GetByUserIdAsync(int userId, int take = 50, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default);
    Task<Notification?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<List<int>> GetActiveDispatcherIdsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(int userId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<List<int>> GetActiveAdminAndDispatcherIdsAsync(CancellationToken cancellationToken = default);
}