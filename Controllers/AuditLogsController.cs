using ApiDemo.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/audit-logs")]
    public class AuditLogsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AuditLogsController(AppDbContext db) => _db = db;

        /// <summary>
        /// Lấy danh sách audit log hệ thống (Admin và HR).
        /// Hỗ trợ lọc theo action, searchTerm (ActorName, Details, EntityName), khoảng thời gian và phân trang.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? action,
            [FromQuery] string? searchTerm,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _db.AuditLogs
                .Include(a => a.PerformedByUser)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(action))
            {
                var trimmedAction = action.Trim();
                query = query.Where(a => a.Action == trimmedAction);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                query = query.Where(a =>
                    (a.ActorName != null && a.ActorName.Contains(term)) ||
                    (a.Details != null && a.Details.Contains(term)) ||
                    (a.EntityName != null && a.EntityName.Contains(term)) ||
                    (a.Action != null && a.Action.Contains(term)) ||
                    (a.IpAddress != null && a.IpAddress.Contains(term)));
            }

            if (fromDate.HasValue)
            {
                var from = fromDate.Value.Date;
                query = query.Where(a => a.CreatedAt >= from);
            }

            if (toDate.HasValue)
            {
                var to = toDate.Value.Date.AddDays(1);
                query = query.Where(a => a.CreatedAt < to);
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(a => a.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new
                {
                    a.Id,
                    a.ActorUserId,
                    ActorName = a.ActorName ?? (a.PerformedByUser != null ? a.PerformedByUser.FullName : "Hệ thống"),
                    ActorRole = a.ActorRole ?? (a.PerformedByUser != null ? a.PerformedByUser.Role : "System"),
                    a.Action,
                    a.EntityName,
                    a.EntityId,
                    Details = a.Details ?? a.Note ?? string.Empty,
                    a.OldValue,
                    a.NewValue,
                    a.IpAddress,
                    a.CreatedAt
                })
                .ToListAsync();

            return Ok(new
            {
                items,
                totalCount = total,
                pageNumber,
                pageSize,
                totalPages = (int)Math.Ceiling((double)total / pageSize)
            });
        }

        /// <summary>Lấy chi tiết audit log theo Id.</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var log = await _db.AuditLogs
                .Include(a => a.PerformedByUser)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (log is null) return NotFound(new { message = $"Không tìm thấy audit log có Id = {id}." });

            return Ok(new
            {
                log.Id,
                log.ActorUserId,
                ActorName = log.ActorName ?? (log.PerformedByUser != null ? log.PerformedByUser.FullName : "Hệ thống"),
                ActorRole = log.ActorRole ?? (log.PerformedByUser != null ? log.PerformedByUser.Role : "System"),
                log.Action,
                log.EntityName,
                log.EntityId,
                Details = log.Details ?? log.Note ?? string.Empty,
                log.OldValue,
                log.NewValue,
                log.IpAddress,
                log.CreatedAt
            });
        }
    }
}
