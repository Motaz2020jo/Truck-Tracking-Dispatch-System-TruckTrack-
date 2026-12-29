using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Repository;

public interface IUserRepository
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithRoleAsync(string email, CancellationToken cancellationToken = default);
    Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken cancellationToken = default);
    Task<User?> GetByIdWithRoleAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<User>> GetAllWithRoleAsync(CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

}