using System.Security.Claims;
using ApiDemo.Data;
using ApiDemo.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ApiDemo.Services;

public class AuditLogService : IAuditLogService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(
        AppDbContext db,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditLogService> logger)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task LogAsync(
        string action,
        string entityName,
        int entityId,
        string details,
        string? oldValue = null,
        string? newValue = null)
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            int? actorId = null;
            string? actorName = null;
            string? actorRole = null;
            string? ipAddress = null;

            if (httpContext != null)
            {
                var user = httpContext.User;
                if (user?.Identity?.IsAuthenticated == true)
                {
                    var idClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                               ?? user.FindFirst("sub")?.Value
                               ?? user.FindFirst("id")?.Value;
                    if (int.TryParse(idClaim, out var parsedId))
                    {
                        actorId = parsedId;
                    }

                    actorName = user.FindFirst(ClaimTypes.Name)?.Value
                             ?? user.FindFirst("name")?.Value
                             ?? user.FindFirst("FullName")?.Value;

                    actorRole = user.FindFirst(ClaimTypes.Role)?.Value
                             ?? user.FindFirst("role")?.Value;
                }

                ipAddress = httpContext.Connection.RemoteIpAddress?.ToString()
                         ?? httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            }

            var auditLog = new AuditLog
            {
                ActorUserId = actorId,
                PerformedByUserId = actorId,
                ActorName = actorName ?? (actorId.HasValue ? $"User #{actorId}" : "Hệ thống"),
                ActorRole = actorRole ?? (actorId.HasValue ? "User" : "System"),
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = details,
                OldValue = oldValue,
                NewValue = newValue,
                IpAddress = ipAddress,
                CreatedAt = DateTime.Now
            };

            _db.AuditLogs.Add(auditLog);
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi ghi nhật ký hệ thống (Audit Log): {Action} on {EntityName} #{EntityId}", action, entityName, entityId);
        }
    }
}
