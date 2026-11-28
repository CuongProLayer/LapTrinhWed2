using System.Security.Claims;
using ApiDemo.Data;
using ApiDemo.DTOs.Assistant;
using ApiDemo.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class AssistantContextService : IAssistantContextService
{
    private readonly AppDbContext _db;
    private const int MaxConcurrentLeavesPerDay = 3;

    public AssistantContextService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<AssistantDataContext> GetContextForUserAsync(ClaimsPrincipal userPrincipal, int? year = null)
    {
        var idStr = userPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? userPrincipal.FindFirst("sub")?.Value;
        int.TryParse(idStr, out var userId);

        var user = await _db.Users
            .Include(u => u.DepartmentNav)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            throw new UnauthorizedAccessException("Không tìm thấy thông tin tài khoản đang đăng nhập.");
        }

        var role = user.Role;
        var targetYear = year ?? DateTime.Now.Year;
        var today = DateTime.Today;

        var context = new AssistantDataContext
        {
            UserId = user.Id,
            FullName = user.FullName,
            Role = role,
            DepartmentName = user.DepartmentNav?.Name ?? user.Department ?? "Chung",
            DepartmentId = user.DepartmentId,
            TargetYear = targetYear
        };

        // 1. Quỹ phép cá nhân theo targetYear
        var balance = await _db.LeaveBalances
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.UserId == user.Id && b.Year == targetYear);

        if (balance != null)
        {
            context.IsBalanceInitialized = true;
            context.AnnualTotalDays = balance.TotalDays;
            context.AnnualUsedDays = balance.UsedDays;
            context.AnnualPendingDays = balance.PendingDays;
            context.AnnualRemainingDays = Math.Max(0m, balance.TotalDays - balance.UsedDays - balance.PendingDays);
        }
        else
        {
            context.IsBalanceInitialized = false;
            context.AnnualTotalDays = 0m;
            context.AnnualUsedDays = 0m;
            context.AnnualPendingDays = 0m;
            context.AnnualRemainingDays = 0m;
        }

        // 2. 5 đơn xin nghỉ gần nhất của cá nhân
        var personalRequests = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r => r.UserId == user.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .ToListAsync();

        context.RecentPersonalRequests = personalRequests.Select(r => new AssistantLeaveRequestItem
        {
            Id = r.Id,
            StartDate = r.StartDate.ToString("dd/MM/yyyy"),
            EndDate = r.EndDate.ToString("dd/MM/yyyy"),
            TotalDays = r.TotalDays,
            Session = r.Session,
            Status = r.Status,
            Reason = r.Reason,
            ReviewNote = r.ReviewNote
        }).ToList();

        // 3. Các ngày lễ sắp tới trong năm từ hôm nay trở đi
        var holidays = await _db.Holidays
            .AsNoTracking()
            .Where(h => h.IsActive && (h.Year == null || h.Year == targetYear) && h.Date >= today)
            .OrderBy(h => h.Date)
            .Take(6)
            .ToListAsync();

        context.UpcomingHolidays = holidays.Select(h => new AssistantHolidayItem
        {
            Name = h.Name,
            Date = h.Date.ToString("dd/MM/yyyy"),
            Note = h.Note
        }).ToList();

        // 4. Các ngày trong 30 ngày tới đã kín 3/3 người nghỉ
        var next30DaysEnd = today.AddDays(30);
        var requestsNext30Days = await _db.LeaveRequests
            .AsNoTracking()
            .Where(r => (r.Status == "Approved" || r.Status == "Pending") &&
                        r.StartDate.Date <= next30DaysEnd &&
                        r.EndDate.Date >= today)
            .ToListAsync();

        var holidayListAll = await _db.Holidays
            .AsNoTracking()
            .Where(h => h.IsActive)
            .ToListAsync();

        var fullyBookedList = new List<string>();
        for (var d = today; d <= next30DaysEnd; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday) continue;

            bool isHoliday = holidayListAll.Any(h =>
                (h.Year.HasValue && h.Date.Date == d.Date) ||
                (!h.Year.HasValue && h.Date.Day == d.Day && h.Date.Month == d.Month));
            if (isHoliday) continue;

            var count = requestsNext30Days
                .Where(r => r.StartDate.Date <= d.Date && r.EndDate.Date >= d.Date)
                .Select(r => r.UserId)
                .Distinct()
                .Count();

            if (count >= MaxConcurrentLeavesPerDay)
            {
                fullyBookedList.Add($"{d:dd/MM/yyyy} ({count}/{MaxConcurrentLeavesPerDay} người)");
            }
        }
        context.FullyBookedDatesNext30Days = fullyBookedList;

        // 5. Dữ liệu bổ sung theo phân quyền:
        if (role == UserRoles.Manager)
        {
            // Manager xem đơn của phòng ban mình
            var deptId = user.DepartmentId;
            if (deptId.HasValue)
            {
                var pendingList = await _db.LeaveRequests
                    .Include(r => r.User)
                    .AsNoTracking()
                    .Where(r => r.Status == "Pending" && r.User != null && r.User.DepartmentId == deptId.Value)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();

                context.ManagerPendingRequestsCount = pendingList.Count;
                context.ManagerPendingRequests = pendingList.Take(5).Select(r => new AssistantPendingItem
                {
                    RequestId = r.Id,
                    EmployeeName = r.User?.FullName ?? "Nhân viên",
                    Department = context.DepartmentName,
                    StartDate = r.StartDate.ToString("dd/MM/yyyy"),
                    EndDate = r.EndDate.ToString("dd/MM/yyyy"),
                    TotalDays = r.TotalDays,
                    Reason = r.Reason
                }).ToList();

                var onLeaveToday = await _db.LeaveRequests
                    .Include(r => r.User)
                    .AsNoTracking()
                    .Where(r => r.Status == "Approved" &&
                                r.User != null &&
                                r.User.DepartmentId == deptId.Value &&
                                r.StartDate.Date <= today &&
                                r.EndDate.Date >= today)
                    .Select(r => r.User!.FullName)
                    .Distinct()
                    .ToListAsync();

                context.ManagerDepartmentOnLeaveToday = onLeaveToday;
            }
        }
        else if (role == UserRoles.Admin || role == UserRoles.HR)
        {
            // Admin / HR: Toàn công ty
            context.TotalActiveEmployees = await _db.Users.CountAsync(u => u.IsActive);

            var companyPending = await _db.LeaveRequests
                .Include(r => r.User)
                    .ThenInclude(u => u!.DepartmentNav)
                .AsNoTracking()
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            context.CompanyPendingRequestsCount = companyPending.Count;
            context.CompanyRecentPendingRequests = companyPending.Take(5).Select(r => new AssistantPendingItem
            {
                RequestId = r.Id,
                EmployeeName = r.User?.FullName ?? "Nhân viên",
                Department = r.User?.DepartmentNav?.Name ?? r.User?.Department ?? "Chung",
                StartDate = r.StartDate.ToString("dd/MM/yyyy"),
                EndDate = r.EndDate.ToString("dd/MM/yyyy"),
                TotalDays = r.TotalDays,
                Reason = r.Reason
            }).ToList();

            var companyLeaveTodayRaw = await _db.LeaveRequests
                .Include(r => r.User)
                    .ThenInclude(u => u!.DepartmentNav)
                .AsNoTracking()
                .Where(r => r.Status == "Approved" &&
                            r.StartDate.Date <= today &&
                            r.EndDate.Date >= today)
                .ToListAsync();

            context.CompanyOnLeaveToday = companyLeaveTodayRaw
                .Where(r => r.User != null)
                .Select(r => new AssistantEmployeeOnLeaveItem
                {
                    EmployeeName = r.User!.FullName,
                    Department = r.User.DepartmentNav?.Name ?? r.User.Department ?? "Chung"
                })
                .GroupBy(x => new { x.EmployeeName, x.Department })
                .Select(g => g.First())
                .ToList();

            // Thống kê ngày nghỉ theo phòng ban
            var departments = await _db.Departments
                .Include(d => d.Users)
                .AsNoTracking()
                .Where(d => d.IsActive)
                .ToListAsync();

            var yearApproved = await _db.LeaveRequests
                .Include(r => r.User)
                .AsNoTracking()
                .Where(r => r.Status == "Approved" && (r.StartDate.Year == targetYear || r.EndDate.Year == targetYear))
                .ToListAsync();

            context.DepartmentLeaveStats = departments.Select(d => new AssistantDepartmentLeaveStats
            {
                DepartmentName = d.Name,
                TotalEmployees = d.Users.Count(u => u.IsActive),
                TotalDaysTaken = yearApproved.Where(r => r.User?.DepartmentId == d.Id).Sum(r => r.TotalDays)
            }).ToList();
        }

        return context;
    }
}
