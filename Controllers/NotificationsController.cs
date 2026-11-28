using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public NotificationsController(AppDbContext db) => _db = db;

        /// <summary>Lấy danh sách thông báo của một nhân viên.</summary>
        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetByUser(int userId, [FromQuery] bool? isRead)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == userId))
                return NotFound(new { message = $"Không tìm thấy nhân viên có Id = {userId}." });

            var query = _db.Notifications
                .Where(n => n.UserId == userId);

            if (isRead.HasValue)
                query = query.Where(n => n.IsRead == isRead.Value);

            var result = await query
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    n.Id,
                    n.UserId,
                    n.LeaveRequestId,
                    n.Title,
                    n.Message,
                    n.Type,
                    n.IsRead,
                    n.ReadAt,
                    n.CreatedAt
                })
                .ToListAsync();

            return Ok(result);
        }

        /// <summary>Đếm số thông báo chưa đọc.</summary>
        [HttpGet("user/{userId:int}/unread-count")]
        public async Task<IActionResult> GetUnreadCount(int userId)
        {
            var count = await _db.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            return Ok(new { userId, unreadCount = count });
        }

        /// <summary>Đánh dấu một thông báo là đã đọc.</summary>
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notification = await _db.Notifications.FindAsync(id);
            if (notification is null) return NotFound(new { message = $"Không tìm thấy thông báo có Id = {id}." });

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.Now;
                await _db.SaveChangesAsync();
            }

            return Ok(new { notification.Id, notification.IsRead, notification.ReadAt });
        }

        /// <summary>Đánh dấu tất cả thông báo của một nhân viên là đã đọc.</summary>
        [HttpPatch("user/{userId:int}/read-all")]
        public async Task<IActionResult> MarkAllAsRead(int userId)
        {
            var unread = await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.Now;
            }

            await _db.SaveChangesAsync();
            return Ok(new { message = $"Đã đánh dấu {unread.Count} thông báo là đã đọc." });
        }

        /// <summary>Tạo thông báo mới (Admin/hệ thống).</summary>
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateNotificationDto dto)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId))
                return BadRequest(new { message = "Nhân viên không tồn tại." });

            if (dto.LeaveRequestId.HasValue &&
                !await _db.LeaveRequests.AnyAsync(r => r.Id == dto.LeaveRequestId.Value))
                return BadRequest(new { message = "Đơn nghỉ không tồn tại." });

            var notification = new Notification
            {
                UserId = dto.UserId,
                LeaveRequestId = dto.LeaveRequestId,
                Title = dto.Title.Trim(),
                Message = dto.Message.Trim(),
                Type = dto.Type.Trim()
            };

            _db.Notifications.Add(notification);
            await _db.SaveChangesAsync();

            return CreatedAtAction(null, new { id = notification.Id }, notification);
        }

        /// <summary>Xóa thông báo (Admin).</summary>
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var notification = await _db.Notifications.FindAsync(id);
            if (notification is null) return NotFound(new { message = $"Không tìm thấy thông báo có Id = {id}." });

            _db.Notifications.Remove(notification);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
