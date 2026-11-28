using System.Security.Claims;
using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.Notifications;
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

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                       ?? User.FindFirst("sub")?.Value;
            int.TryParse(idClaim, out var userId);
            return userId;
        }

        /// <summary>Lấy 20 thông báo mới nhất của người dùng hiện tại kèm số đếm chưa đọc.</summary>
        [HttpGet("me")]
        public async Task<IActionResult> GetMyNotifications()
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId <= 0)
                return Unauthorized(ApiResponseFactory.Failure("Bạn chưa đăng nhập hoặc Token không hợp lệ."));

            var unreadCount = await _db.Notifications
                .CountAsync(n => n.UserId == currentUserId && !n.IsRead);

            var items = await _db.Notifications
                .Where(n => n.UserId == currentUserId)
                .OrderByDescending(n => n.Id)
                .Take(20)
                .Select(n => new NotificationResponseDto
                {
                    Id = n.Id,
                    UserId = n.UserId,
                    LeaveRequestId = n.LeaveRequestId,
                    RelatedRequestId = n.RelatedRequestId ?? n.LeaveRequestId,
                    RedirectUrl = n.RedirectUrl,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    IsRead = n.IsRead,
                    ReadAt = n.ReadAt,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync();

            return Ok(ApiResponseFactory.Success(new
            {
                items,
                unreadCount,
                totalCount = items.Count
            }));
        }

        /// <summary>Lấy danh sách thông báo của một nhân viên (Admin/Manager hoặc chính chủ).</summary>
        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetByUser(int userId, [FromQuery] bool? isRead)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId != userId && !User.IsInRole(UserRoles.Admin) && !User.IsInRole(UserRoles.HR))
            {
                return Forbid();
            }

            if (!await _db.Users.AnyAsync(u => u.Id == userId))
                return NotFound(ApiResponseFactory.Failure($"Không tìm thấy nhân viên có Id = {userId}."));

            var query = _db.Notifications
                .Where(n => n.UserId == userId);

            if (isRead.HasValue)
                query = query.Where(n => n.IsRead == isRead.Value);

            var result = await query
                .OrderByDescending(n => n.Id)
                .Select(n => new NotificationResponseDto
                {
                    Id = n.Id,
                    UserId = n.UserId,
                    LeaveRequestId = n.LeaveRequestId,
                    RelatedRequestId = n.RelatedRequestId ?? n.LeaveRequestId,
                    RedirectUrl = n.RedirectUrl,
                    Title = n.Title,
                    Message = n.Message,
                    Type = n.Type,
                    IsRead = n.IsRead,
                    ReadAt = n.ReadAt,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync();

            return Ok(result);
        }

        /// <summary>Đếm số thông báo chưa đọc của người dùng.</summary>
        [HttpGet("user/{userId:int}/unread-count")]
        public async Task<IActionResult> GetUnreadCount(int userId)
        {
            var count = await _db.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            return Ok(new { userId, unreadCount = count });
        }

        /// <summary>Đánh dấu một thông báo là đã đọc (kiểm tra quyền sở hữu).</summary>
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var currentUserId = GetCurrentUserId();
            var notification = await _db.Notifications.FindAsync(id);
            if (notification is null)
                return NotFound(ApiResponseFactory.Failure($"Không tìm thấy thông báo có Id = {id}."));

            if (currentUserId > 0 && notification.UserId != currentUserId && !User.IsInRole(UserRoles.Admin))
            {
                return Forbid();
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }

            return Ok(ApiResponseFactory.Success(new { notification.Id, notification.IsRead, notification.ReadAt }));
        }

        /// <summary>Đánh dấu tất cả thông báo của người dùng hiện tại là đã đọc.</summary>
        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsReadCurrentUser()
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId <= 0)
                return Unauthorized(ApiResponseFactory.Failure("Bạn chưa đăng nhập hoặc Token không hợp lệ."));

            var unread = await _db.Notifications
                .Where(n => n.UserId == currentUserId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            return Ok(ApiResponseFactory.Success(new { count = unread.Count, message = $"Đã đánh dấu {unread.Count} thông báo là đã đọc." }));
        }

        /// <summary>Đánh dấu tất cả thông báo của một nhân viên là đã đọc.</summary>
        [HttpPatch("user/{userId:int}/read-all")]
        public async Task<IActionResult> MarkAllAsRead(int userId)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId != userId && !User.IsInRole(UserRoles.Admin))
            {
                return Forbid();
            }

            var unread = await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
                n.ReadAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            return Ok(ApiResponseFactory.Success(new { count = unread.Count, message = $"Đã đánh dấu {unread.Count} thông báo là đã đọc." }));
        }

        /// <summary>Tạo thông báo mới (Admin/hệ thống).</summary>
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateNotificationDto dto)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId))
                return BadRequest(ApiResponseFactory.Failure("Nhân viên không tồn tại."));

            if (dto.LeaveRequestId.HasValue &&
                !await _db.LeaveRequests.AnyAsync(r => r.Id == dto.LeaveRequestId.Value))
                return BadRequest(ApiResponseFactory.Failure("Đơn nghỉ không tồn tại."));

            var notification = new Notification
            {
                UserId = dto.UserId,
                LeaveRequestId = dto.LeaveRequestId,
                RelatedRequestId = dto.LeaveRequestId,
                Title = dto.Title.Trim(),
                Message = dto.Message.Trim(),
                Type = dto.Type.Trim(),
                CreatedAt = DateTime.UtcNow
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
            if (notification is null)
                return NotFound(ApiResponseFactory.Failure($"Không tìm thấy thông báo có Id = {id}."));

            _db.Notifications.Remove(notification);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
