using ApiDemo.Data;
using ApiDemo.Models;
using ApiDemo.Repositories;

namespace ApiDemo.BackgroundServices;

public class LeaveReminderBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<LeaveReminderBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1); // Kiểm tra mỗi giờ

    public LeaveReminderBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<LeaveReminderBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("LeaveReminderBackgroundService đã khởi động.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingLeaveRequestsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra trong quá trình quét đơn nghỉ phép của BackgroundService.");
            }

            try
            {
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("LeaveReminderBackgroundService đang dừng.");
    }

    private async Task ProcessPendingLeaveRequestsAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var threshold = DateTime.Now.AddHours(-48);
        var pendingRequests = await uow.LeaveRequests.GetPendingOlderThanAsync(threshold);

        if (!pendingRequests.Any())
        {
            _logger.LogInformation("Không có đơn nghỉ phép PENDING nào quá 48h.");
            return;
        }

        _logger.LogWarning("Phát hiện {Count} đơn nghỉ phép đang PENDING quá 48h cần xử lý.", pendingRequests.Count);

        foreach (var req in pendingRequests)
        {
            var alreadyReminded = uow.Context.Notifications.Any(n =>
                n.LeaveRequestId == req.Id && n.Type == "LeavePendingReminder");

            if (!alreadyReminded)
            {
                var managerId = req.User?.DepartmentNav?.ManagerId;
                if (managerId.HasValue)
                {
                    uow.Context.Notifications.Add(new Notification
                    {
                        UserId = managerId.Value,
                        LeaveRequestId = req.Id,
                        Title = "Nhắc nhở: Đơn nghỉ phép quá hạn 48h",
                        Message = $"Đơn nghỉ phép LR-{req.CreatedAt.Year:D4}-{req.Id:D3} của {req.User?.FullName} đã chờ duyệt hơn 48 giờ. Vui lòng kiểm tra và xử lý.",
                        Type = "LeavePendingReminder",
                        IsRead = false,
                        CreatedAt = DateTime.Now
                    });
                }
            }
        }

        await uow.SaveChangesAsync();
    }
}
