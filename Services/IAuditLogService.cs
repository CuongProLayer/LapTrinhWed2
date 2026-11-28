namespace ApiDemo.Services;

public interface IAuditLogService
{
    Task LogAsync(
        string action,
        string entityName,
        int entityId,
        string details,
        string? oldValue = null,
        string? newValue = null);
}
