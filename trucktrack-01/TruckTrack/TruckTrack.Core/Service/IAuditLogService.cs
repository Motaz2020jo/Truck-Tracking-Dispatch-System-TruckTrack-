using TruckTrack.Core.DTOs.AuditLogs;
using TruckTrack.Core.DTOs.Common;

namespace TruckTrack.Core.Service;

public interface IAuditLogService
{
    Task RecordAsync(int userId, string action, string entityName, int entityId, string? details, CancellationToken cancellationToken);
    Task<PagedResultDto<AuditLogResponseDto>> GetAsync(AuditLogQueryDto query, CancellationToken cancellationToken);
}
