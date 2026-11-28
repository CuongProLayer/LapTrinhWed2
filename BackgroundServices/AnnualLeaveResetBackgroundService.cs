using ApiDemo.Services;

namespace ApiDemo.BackgroundServices;

public class AnnualLeaveResetBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AnnualLeaveResetBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(6);

    public AnnualLeaveResetBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<AnnualLeaveResetBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AnnualLeaveResetBackgroundService đã bắt đầu chạy.");

        // 1. Khi server vừa khởi động: Tự động đảm bảo quỹ phép năm hiện tại đã được cấp đủ cho toàn bộ nhân sự
        try
        {
            await RunInitializationAsync(DateTime.Now.Year);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tự động khởi tạo quỹ phép đầu phiên khởi động cho năm {Year}", DateTime.Now.Year);
        }

        // 2. Chạy vòng lặp định kỳ mỗi 6 giờ kiểm tra khi bước sang năm mới
        using var timer = new PeriodicTimer(_checkInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var currentYear = DateTime.Now.Year;
                await RunInitializationAsync(currentYear);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra trong quá trình quét tự động cấp quỹ phép năm mới của BackgroundService.");
            }
        }

        _logger.LogInformation("AnnualLeaveResetBackgroundService đang dừng.");
    }

    private async Task RunInitializationAsync(int year)
    {
        using var scope = _serviceProvider.CreateScope();
        var balanceService = scope.ServiceProvider.GetRequiredService<ILeaveBalanceService>();
        var result = await balanceService.InitializeBalancesForYearAsync(year);
        if (result.NewlyInitializedCount > 0)
        {
            _logger.LogInformation("BackgroundService: Tự động cấp thành công 12 ngày phép năm {Year} cho {Count} nhân sự mới.", year, result.NewlyInitializedCount);
        }
    }
}
