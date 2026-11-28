using ApiDemo.Data;
using ApiDemo.DTOs.Reports;
using ApiDemo.Repositories;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class ReportService : IReportService
{
    private readonly IUnitOfWork _uow;

    public ReportService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<DashboardReportDto> GetDashboardStatsAsync(int? year = null)
    {
        var targetYear = year ?? DateTime.Now.Year;
        var today = DateTime.Today;

        var totalEmployees = await _uow.Context.Users.CountAsync(u => u.IsActive);
        var pendingCount = await _uow.LeaveRequests.GetCountByStatusAsync("Pending", targetYear);
        var approvedCount = await _uow.LeaveRequests.GetCountByStatusAsync("Approved", targetYear);
        var rejectedCount = await _uow.LeaveRequests.GetCountByStatusAsync("Rejected", targetYear);
        var onLeaveToday = await _uow.LeaveRequests.GetEmployeesOnLeaveCountAsync(today);

        var yearRequests = await _uow.LeaveRequests.GetByYearAsync(targetYear);

        // Thống kê 12 tháng của năm targetYear
        var monthlyStats = new List<MonthlyLeaveStatsDto>();
        for (int m = 1; m <= 12; m++)
        {
            var inMonth = yearRequests
                .Where(r => r.StartDate.Month == m && r.StartDate.Year == targetYear && r.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                .ToList();

            monthlyStats.Add(new MonthlyLeaveStatsDto
            {
                Month = m,
                TotalRequests = inMonth.Count,
                TotalDays = inMonth.Sum(r => r.TotalDays)
            });
        }

        // Thống kê theo phòng ban (Left-join tất cả phòng ban đang hoạt động)
        var departments = await _uow.Context.Departments
            .Include(d => d.Users)
            .Where(d => d.IsActive)
            .OrderBy(d => d.Id)
            .ToListAsync();

        var departmentStats = new List<DepartmentLeaveStatsDto>();
        foreach (var dept in departments)
        {
            var deptRequests = yearRequests
                .Where(r => (r.User?.DepartmentId == dept.Id || (r.User != null && r.User.Department == dept.Name)) && r.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                .ToList();

            departmentStats.Add(new DepartmentLeaveStatsDto
            {
                DepartmentId = dept.Id,
                DepartmentName = dept.Name,
                TotalEmployees = dept.Users.Count(u => u.IsActive),
                TotalRequests = deptRequests.Count,
                TotalDaysTaken = deptRequests.Sum(r => r.TotalDays)
            });
        }

        return new DashboardReportDto
        {
            TotalEmployees = totalEmployees,
            PendingRequestsCount = pendingCount,
            ApprovedRequestsCount = approvedCount,
            RejectedRequestsCount = rejectedCount,
            EmployeesOnLeaveTodayCount = onLeaveToday,
            MonthlyStats = monthlyStats,
            DepartmentStats = departmentStats
        };
    }

    public async Task<byte[]> ExportLeaveRequestsToExcelAsync(int year, int? month = null, int? departmentId = null)
    {
        var query = _uow.Context.LeaveRequests
            .Include(r => r.User)
                .ThenInclude(u => u!.DepartmentNav)
            .Include(r => r.LeaveType)
            .Include(r => r.ReviewedBy)
            .Where(r => r.StartDate.Year == year || r.EndDate.Year == year);

        if (month.HasValue && month.Value >= 1 && month.Value <= 12)
        {
            query = query.Where(r => r.StartDate.Month == month.Value);
        }

        if (departmentId.HasValue)
        {
            query = query.Where(r => r.User != null && r.User.DepartmentId == departmentId.Value);
        }

        var list = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add($"Nghỉ phép {year}");

        // Title
        worksheet.Cell("A1").Value = $"BÁO CÁO TỔNG HỢP NGHỈ PHÉP NĂM {year}" + (month.HasValue ? $" (THÁNG {month.Value})" : "");
        worksheet.Range("A1:N1").Merge();
        worksheet.Cell("A1").Style.Font.Bold = true;
        worksheet.Cell("A1").Style.Font.FontSize = 16;
        worksheet.Cell("A1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        worksheet.Cell("A1").Style.Fill.BackgroundColor = XLColor.FromArgb(9, 76, 181);
        worksheet.Cell("A1").Style.Font.FontColor = XLColor.White;

        // Subtitle
        worksheet.Cell("A2").Value = $"Ngày xuất: {DateTime.Now:dd/MM/yyyy HH:mm:ss} | Tổng số đơn: {list.Count}";
        worksheet.Range("A2:N2").Merge();
        worksheet.Cell("A2").Style.Font.Italic = true;
        worksheet.Cell("A2").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        // Header Row
        var headers = new[]
        {
            "STT", "Mã Đơn", "Mã NV", "Họ Và Tên", "Phòng Ban",
            "Loại Phép", "Ngày Bắt Đầu", "Ngày Kết Thúc", "Ca Nghỉ",
            "Số Ngày", "Lý Do", "Trạng Thái", "Người Duyệt", "Ngày Tạo"
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = worksheet.Cell(4, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(240, 244, 250);
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Data Rows
        int row = 5;
        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            var dept = item.User?.DepartmentNav?.Name ?? item.User?.Department ?? "N/A";

            worksheet.Cell(row, 1).Value = i + 1;
            worksheet.Cell(row, 2).Value = $"LR-{item.CreatedAt.Year:D4}-{item.Id:D3}";
            worksheet.Cell(row, 3).Value = $"NV{657912330 + item.UserId}";
            worksheet.Cell(row, 4).Value = item.User?.FullName ?? "N/A";
            worksheet.Cell(row, 5).Value = dept;
            worksheet.Cell(row, 6).Value = item.LeaveType?.Name ?? "Phép năm";
            worksheet.Cell(row, 7).Value = item.StartDate.ToString("dd/MM/yyyy");
            worksheet.Cell(row, 8).Value = item.EndDate.ToString("dd/MM/yyyy");
            worksheet.Cell(row, 9).Value = item.Session ?? "FullDay";
            worksheet.Cell(row, 10).Value = (double)item.TotalDays;
            worksheet.Cell(row, 11).Value = item.Reason;
            worksheet.Cell(row, 12).Value = item.Status;
            worksheet.Cell(row, 13).Value = item.ReviewedBy?.FullName ?? "Chưa duyệt";
            worksheet.Cell(row, 14).Value = item.CreatedAt.ToString("dd/MM/yyyy HH:mm");

            // Status Styling
            var statusCell = worksheet.Cell(row, 12);
            if (item.Status == "Approved")
            {
                statusCell.Style.Font.FontColor = XLColor.Green;
            }
            else if (item.Status == "Rejected")
            {
                statusCell.Style.Font.FontColor = XLColor.Red;
            }
            else if (item.Status == "Pending")
            {
                statusCell.Style.Font.FontColor = XLColor.Orange;
            }

            for (int col = 1; col <= 14; col++)
            {
                worksheet.Cell(row, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }

            row++;
        }

        worksheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }
}
