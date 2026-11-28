using ApiDemo.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class AuditLogsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AuditLogsController(AppDbContext db) => _db = db;

        /// <summary>
        /// Lấy danh sách audit log (Admin only).
        /// Hỗ trợ lọc theo entity, action, người thực hiện, khoảng thời gian.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? entityName,
            [FromQuery] int? entityId,
            [FromQuery] string? action,
            [FromQuery] int? performedByUserId,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _db.AuditLogs
                .Include(a => a.PerformedByUser)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(entityName))
                query = query.Where(a => a.EntityName == entityName);

            if (entityId.HasValue)
                query = query.Where(a => a.EntityId == entityId.Value);

            if (!string.IsNullOrWhiteSpace(action))
                query = query.Where(a => a.Action == action);

            if (performedByUserId.HasValue)
                query = query.Where(a => a.PerformedByUserId == performedByUserId.Value);

            if (from.HasValue)
                query = query.Where(a => a.CreatedAt >= from.Value);

            if (to.HasValue)
                query = query.Where(a => a.CreatedAt <= to.Value.AddDays(1));

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(a => a.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new
                {
                    a.Id,
                    a.EntityName,
                    a.EntityId,
                    a.Action,
                    a.OldValue,
                    a.NewValue,
                    a.Note,
                    a.IpAddress,
                    a.CreatedAt,
                    PerformedBy = a.PerformedByUser == null ? null : new
                    {
                        a.PerformedByUser.Id,
                        a.PerformedByUser.FullName
                    }
                })
                .ToListAsync();

            return Ok(new
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = total,
                TotalPages = (int)Math.Ceiling((double)total / pageSize),
                Items = items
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

            return Ok(log);
        }

        /// <summary>Lấy toàn bộ lịch sử thay đổi của một đơn nghỉ phép.</summary>
        [HttpGet("leave-request/{leaveRequestId:int}")]
        public async Task<IActionResult> GetByLeaveRequest(int leaveRequestId)
        {
            var logs = await _db.AuditLogs
                .Include(a => a.PerformedByUser)
                .Where(a => a.EntityName == "LeaveRequest" && a.EntityId == leaveRequestId)
                .OrderBy(a => a.CreatedAt)
                .Select(a => new
                {
                    a.Id,
                    a.Action,
                    a.OldValue,
                    a.NewValue,
                    a.Note,
                    a.CreatedAt,
                    PerformedBy = a.PerformedByUser == null ? null : new
                    {
                        a.PerformedByUser.Id,
                        a.PerformedByUser.FullName
                    }
                })
                .ToListAsync();

            return Ok(logs);
        }
    }
}
