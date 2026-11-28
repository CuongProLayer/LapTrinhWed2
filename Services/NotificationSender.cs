using ApiDemo.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ApiDemo.Services;

public class NotificationSender : INotificationSender
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationSender> _logger;

    public NotificationSender(IHubContext<NotificationHub> hubContext, ILogger<NotificationSender> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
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
