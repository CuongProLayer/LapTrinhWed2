using ApiDemo.Data;
using ApiDemo.DTOs.Notifications;
using ApiDemo.Hubs;
using ApiDemo.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _context;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        AppDbContext context,
        IHubContext<NotificationHub> hubContext,
        ILogger<NotificationService> logger)
    {
        _context = context;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SendToUsersAsync(
        IEnumerable<int> recipientUserIds,
        string title,
        string message,
        string type,
        int? relatedRequestId = null,
        string? redirectUrl = null)
    {
        var distinctIds = recipientUserIds.Where(id => id > 0).Distinct().ToList();
        if (!distinctIds.Any()) return;

        var notifications = new List<Notification>();
        var now = DateTime.Now;

        foreach (var userId in distinctIds)
        {
            var notif = new Notification
            {
                UserId = userId,
                Title = title.Trim(),
                Message = message.Trim(),
                Type = type,
                LeaveRequestId = relatedRequestId,
                RelatedRequestId = relatedRequestId,
                RedirectUrl = redirectUrl,
                IsRead = false,
                CreatedAt = now
            };
            notifications.Add(notif);
        }

        try
        {
            await _context.Notifications.AddRangeAsync(notifications);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lưu thông báo vào Database.");
        }

        // Đẩy Real-time qua SignalR tới từng người nhận
        foreach (var notif in notifications)
        {
            try
            {
                var dto = new NotificationResponseDto
                {
                    Id = notif.Id,
                    UserId = notif.UserId,
                    LeaveRequestId = notif.LeaveRequestId,
                    RelatedRequestId = notif.RelatedRequestId,
                    RedirectUrl = notif.RedirectUrl,
                    Title = notif.Title,
                    Message = notif.Message,
                    Type = notif.Type,
                    IsRead = notif.IsRead,
                    CreatedAt = notif.CreatedAt
                };

                await _hubContext.Clients.Group($"user_{notif.UserId}")
                    .SendAsync("ReceiveNotification", dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đẩy SignalR ReceiveNotification tới User {UserId}", notif.UserId);
            }
        }
    }

    public async Task SendToUserAsync(int userId, string title, string message, object? extraData = null)
    {
        try
        {
            await _hubContext.Clients.Group($"user_{userId}").SendAsync("ReceiveNotification", new
            {
                title,
                message,
                extraData,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi SignalR notification tới User {UserId}", userId);
        }
    }

    public async Task SendToRoleAsync(string role, string title, string message, object? extraData = null)
    {
        try
        {
            await _hubContext.Clients.Group($"role_{role}").SendAsync("ReceiveNotification", new
            {
                title,
                message,
                extraData,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi gửi SignalR notification tới Role {Role}", role);
        }
    }
}
