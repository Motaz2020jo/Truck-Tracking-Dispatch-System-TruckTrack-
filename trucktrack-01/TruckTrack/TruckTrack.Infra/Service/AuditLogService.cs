using Microsoft.EntityFrameworkCore;
using TruckTrack.Core.DTOs.AuditLogs;
using TruckTrack.Core.DTOs.Common;
using TruckTrack.Core.Entities;
using TruckTrack.Core.Service;
using TruckTrack.Infra.Data;

namespace TruckTrack.Infra.Service;

public class AuditLogService(AppDbContext dbContext) : IAuditLogService
{
    public async Task RecordAsync(int userId, string action, string entityName, int entityId, string? details, CancellationToken cancellationToken)
    {
        dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details,
            Timestamp = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResultDto<AuditLogResponseDto>> GetAsync(AuditLogQueryDto query, CancellationToken cancellationToken)
    {
        var logs = dbContext.AuditLogs.AsNoTracking();
        if (query.UserId.HasValue) logs = logs.Where(x => x.UserId == query.UserId.Value);
        if (!string.IsNullOrWhiteSpace(query.Action)) logs = logs.Where(x => x.Action == query.Action);
        if (query.FromDate.HasValue) logs = logs.Where(x => x.Timestamp >= query.FromDate.Value);
        if (query.ToDate.HasValue) logs = logs.Where(x => x.Timestamp <= query.ToDate.Value);
        var totalCount = await logs.CountAsync(cancellationToken);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var items = await logs.OrderByDescending(x => x.Timestamp).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new AuditLogResponseDto
            {
                Id = x.Id, UserId = x.UserId, Action = x.Action, EntityName = x.EntityName,
                EntityId = x.EntityId, Details = x.Details, Timestamp = x.Timestamp
            }).ToListAsync(cancellationToken);
        return new PagedResultDto<AuditLogResponseDto>
        {
            Items = items, TotalCount = totalCount, PageNumber = page, PageSize = pageSize
        };
    }
}
