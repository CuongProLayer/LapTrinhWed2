using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.Reports;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APIdemo.Controllers;

[Authorize(Roles = "Manager,HR,Admin")]
[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>
    /// Thống kê Dashboard: Tổng đơn chờ duyệt, số người nghỉ hôm nay, biểu đồ ngày nghỉ theo tháng/phòng ban.
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard([FromQuery] int? year = null)
    {
        var stats = await _reportService.GetDashboardStatsAsync(year);
        return Ok(ApiResponse<DashboardReportDto>.SuccessResult(stats, "Lấy dữ liệu thống kê dashboard thành công."));
    }

    /// <summary>
    /// Xuất bảng tổng hợp ngày nghỉ theo tháng/năm ra file .xlsx (ClosedXML).
    /// </summary>
    [HttpGet("export-excel")]
    public async Task<IActionResult> ExportExcel([FromQuery] int? year = null, [FromQuery] int? month = null, [FromQuery] int? departmentId = null)
    {
        var targetYear = year ?? DateTime.Now.Year;
        var bytes = await _reportService.ExportLeaveRequestsToExcelAsync(targetYear, month, departmentId);

        var fileName = $"BaoCao_NghiPhep_{targetYear}" + (month.HasValue ? $"_Thang{month.Value:D2}" : "") + ".xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
