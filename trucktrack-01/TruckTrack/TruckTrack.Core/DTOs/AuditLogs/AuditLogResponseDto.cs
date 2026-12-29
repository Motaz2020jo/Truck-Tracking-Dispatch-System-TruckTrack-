namespace TruckTrack.Core.DTOs.AuditLogs;

public class AuditLogResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; }
}
