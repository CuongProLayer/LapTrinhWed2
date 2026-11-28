using ApiDemo.Data;
using ApiDemo.DTOs.LeaveBalances;
using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class LeaveBalanceService : ILeaveBalanceService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<LeaveBalanceService> _logger;

    public LeaveBalanceService(
        AppDbContext context,
        INotificationService notificationService,
        ILogger<LeaveBalanceService> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    /// <summary>
    /// Khởi tạo quỹ 12 ngày nghỉ cho toàn bộ nhân sự đang hoạt động khi bước sang năm mới (Idempotent).
    /// </summary>
    public async Task<YearInitializationResultDto> InitializeBalancesForYearAsync(int targetYear)
    {
        // 1. Lấy LeaveType quỹ chung mặc định (12 ngày/năm)
        var defaultLeaveType = await _context.LeaveTypes
            .OrderBy(lt => lt.Id)
            .FirstOrDefaultAsync(lt => lt.IsActive);

        if (defaultLeaveType == null)
        {
            defaultLeaveType = new LeaveType
            {
                Name = "Nghỉ phép năm (Quỹ chung)",
                Description = "Quỹ nghỉ phép năm chung tối đa 12 ngày làm việc cho mỗi nhân sự",
                DefaultDaysPerYear = 12,
                IsCarryOverAllowed = false,
                IsActive = true,
                CreatedAt = DateTime.Now
            };
            _context.LeaveTypes.Add(defaultLeaveType);
            await _context.SaveChangesAsync();
        }

        // 2. Lấy danh sách toàn bộ Users đang hoạt động
        var activeUsers = await _context.Users
            .Where(u => u.IsActive)
            .ToListAsync();

        var activeUserIds = activeUsers.Select(u => u.Id).ToList();

        // 3. Tìm danh sách UserId đã có LeaveBalance cho targetYear
        var existingBalances = await _context.LeaveBalances
            .Where(lb => lb.Year == targetYear && lb.LeaveTypeId == defaultLeaveType.Id && activeUserIds.Contains(lb.UserId))
            .Select(lb => lb.UserId)
            .ToListAsync();

        var existingUserSet = existingBalances.ToHashSet();
        var missingUserIds = activeUserIds.Where(id => !existingUserSet.Contains(id)).ToList();

        int newlyInitialized = 0;
        var newlyCreatedForUsers = new List<int>();

        // 4. Thực thi trong Database Transaction
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.Now;
            foreach (var userId in missingUserIds)
            {
                var newBalance = new LeaveBalance
                {
                    UserId = userId,
                    LeaveTypeId = defaultLeaveType.Id,
                    Year = targetYear,
                    TotalDays = 12m,
                    UsedDays = 0m,
                    PendingDays = 0m,
                    CarryOverDays = 0m,
                    UpdatedAt = now
                };
                _context.LeaveBalances.Add(newBalance);
                newlyCreatedForUsers.Add(userId);
                newlyInitialized++;
            }

            if (newlyInitialized > 0)
            {
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            _logger.LogInformation("Đã khởi tạo quỹ phép năm {Year}: {NewlyInitialized} nhân sự mới, {Existing} nhân sự đã tồn tại.", targetYear, newlyInitialized, existingUserSet.Count);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Lỗi xảy ra trong Database Transaction khi khởi tạo quỹ phép cho năm {Year}", targetYear);
            throw;
        }

        // 5. Gửi thông báo SignalR + DB tới các nhân sự vừa được cấp quỹ mới
        if (newlyCreatedForUsers.Count > 0)
        {
            try
            {
                await _notificationService.SendToUsersAsync(
                    newlyCreatedForUsers,
                    "Khởi tạo quỹ phép năm mới",
                    $"Quỹ ngày nghỉ năm {targetYear} của bạn đã được khởi tạo với hạn mức 12 ngày.",
                    "ANNUAL_RESET",
                    null,
                    "/employee/dashboard"
                );
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không thể gửi thông báo cấp quỹ phép năm {Year} tới nhân viên.", targetYear);
            }
        }

        return new YearInitializationResultDto
        {
            Year = targetYear,
            TotalActiveUsers = activeUsers.Count,
            NewlyInitializedCount = newlyInitialized,
            AlreadyExistedCount = existingUserSet.Count,
            Message = $"Khởi tạo quỹ phép năm {targetYear} thành công. Cấp mới cho {newlyInitialized} nhân sự, {existingUserSet.Count} nhân sự đã có trước đó."
        };
    }

    /// <summary>
    /// Lấy danh sách các năm có dữ liệu thực tế trong hệ thống, sắp xếp giảm dần.
    /// </summary>
    public async Task<List<int>> GetAvailableYearsAsync()
    {
        var currentYear = DateTime.Now.Year;

        var balanceYears = await _context.LeaveBalances
            .Select(lb => lb.Year)
            .Distinct()
            .ToListAsync();

        var requestStartYears = await _context.LeaveRequests
            .Select(r => r.StartDate.Year)
            .Distinct()
            .ToListAsync();

        var requestEndYears = await _context.LeaveRequests
            .Select(r => r.EndDate.Year)
            .Distinct()
            .ToListAsync();

        var holidayYears = await _context.Holidays
            .Where(h => h.Year.HasValue)
            .Select(h => h.Year!.Value)
            .Distinct()
            .ToListAsync();

        var allYears = balanceYears
            .Union(requestStartYears)
            .Union(requestEndYears)
            .Union(holidayYears)
            .Union(new[] { currentYear, currentYear + 1 })
            .Where(y => y >= 2020 && y <= 2100)
            .OrderByDescending(y => y)
            .ToList();

        return allYears;
    }

    /// <summary>
    /// Lấy tóm tắt số dư quỹ phép của một user theo năm cụ thể.
    /// </summary>
    public async Task<UserLeaveBalanceSummaryDto> GetMyBalanceSummaryAsync(int userId, int year)
    {
        var balance = await _context.LeaveBalances
            .Include(lb => lb.LeaveType)
            .FirstOrDefaultAsync(lb => lb.UserId == userId && lb.Year == year);

        if (balance == null)
        {
            return new UserLeaveBalanceSummaryDto
            {
                IsInitialized = false,
                Year = year,
                UserId = userId,
                TotalDays = 0m,
                UsedDays = 0m,
                PendingDays = 0m,
                Message = $"Quỹ ngày nghỉ năm {year} chưa được khởi tạo cho nhân sự này."
            };
        }

        return new UserLeaveBalanceSummaryDto
        {
            IsInitialized = true,
            Year = year,
            UserId = userId,
            TotalDays = balance.TotalDays,
            UsedDays = balance.UsedDays,
            PendingDays = balance.PendingDays,
            Message = "Lấy thông tin quỹ phép thành công."
        };
    }
}
