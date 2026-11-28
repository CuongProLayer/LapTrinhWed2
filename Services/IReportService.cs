using ApiDemo.DTOs.Reports;

namespace ApiDemo.Services;

public interface IReportService
{
    Task<DashboardReportDto> GetDashboardStatsAsync(int? year = null);
    Task<byte[]> ExportLeaveRequestsToExcelAsync(int year, int? month = null, int? departmentId = null);
}
