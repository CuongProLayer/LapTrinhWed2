using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.LeaveBalances;
using ApiDemo.Models;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Route("api/leave-balances")]
public class LeaveBalancesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILeaveBalanceService _leaveBalanceService;
    private readonly IAuditLogService _auditLogService;

    public LeaveBalancesController(
        AppDbContext db,
        ILeaveBalanceService leaveBalanceService,
        IAuditLogService auditLogService)
    {
        _db = db;
        _leaveBalanceService = leaveBalanceService;
        _auditLogService = auditLogService;
    }

    /// <summary>Khởi tạo lại quỹ 12 ngày nghỉ cho toàn bộ nhân sự khi sang năm mới (Admin/HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost("initialize-year")]
    public async Task<IActionResult> InitializeYear([FromBody] InitializeYearDto dto)
    {
        var currentYear = DateTime.Now.Year;
        if (dto.Year < 2020 || dto.Year > currentYear + 2)
        {
            return BadRequest(ApiResponseFactory.Failure($"Năm khởi tạo không hợp lệ. Chỉ chấp nhận từ 2020 đến {currentYear + 2}."));
        }

        var result = await _leaveBalanceService.InitializeBalancesForYearAsync(dto.Year);

        await _auditLogService.LogAsync(
            "INITIALIZE_YEAR_BALANCE",
            "LeaveBalance",
            dto.Year,
            $"Khởi tạo quỹ phép năm {dto.Year} cho toàn bộ nhân sự. Kết quả: {result.NewlyInitializedCount} tài khoản mới được tạo, {result.AlreadyExistedCount} đã có sẵn.");

        return Ok(ApiResponse<YearInitializationResultDto>.SuccessResult(result, result.Message));
    }

    /// <summary>Lấy danh sách các năm có dữ liệu phép trong hệ thống.</summary>
    [HttpGet("available-years")]
    public async Task<IActionResult> GetAvailableYears()
    {
        var years = await _leaveBalanceService.GetAvailableYearsAsync();
        return Ok(ApiResponse<List<int>>.SuccessResult(years, "Lấy danh sách năm thành công."));
    }

    /// <summary>Lấy tóm tắt quỹ phép của nhân viên đang đăng nhập theo năm.</summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMyBalance([FromQuery] int? year)
    {
        var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? User.FindFirst("sub")?.Value;
        if (!int.TryParse(idClaim, out var currentUserId) || currentUserId <= 0)
        {
            return Unauthorized(ApiResponseFactory.Failure("Không xác định được danh tính người dùng."));
        }

        var targetYear = year ?? DateTime.Now.Year;
        var result = await _leaveBalanceService.GetMyBalanceSummaryAsync(currentUserId, targetYear);
        return Ok(ApiResponse<UserLeaveBalanceSummaryDto>.SuccessResult(result));
    }

    /// <summary>Lấy danh sách tất cả số dư phép (có thể lọc theo userId, year, leaveTypeId).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? userId, [FromQuery] int? year, [FromQuery] int? leaveTypeId)
    {
        var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? User.FindFirst("sub")?.Value;
        int.TryParse(idClaim, out var currentUserId);
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        if (role == UserRoles.Employee || (!userId.HasValue && currentUserId > 0))
        {
            if (role == UserRoles.Employee || !userId.HasValue)
            {
                userId = currentUserId;
            }
        }

        var targetYear = year ?? DateTime.Now.Year;
        var query = _db.LeaveBalances
            .Include(lb => lb.LeaveType)
            .Include(lb => lb.User)
            .Where(lb => lb.Year == targetYear)
            .AsQueryable();

        if (userId.HasValue)
            query = query.Where(lb => lb.UserId == userId.Value);

        if (leaveTypeId.HasValue)
            query = query.Where(lb => lb.LeaveTypeId == leaveTypeId.Value);

        var result = await query
            .OrderBy(lb => lb.UserId)
            .ThenBy(lb => lb.LeaveTypeId)
            .Select(lb => new
            {
                lb.Id,
                lb.UserId,
                UserFullName = lb.User != null ? lb.User.FullName : string.Empty,
                UserEmail = lb.User != null ? lb.User.Email : string.Empty,
                lb.LeaveTypeId,
                LeaveTypeName = lb.LeaveType != null ? lb.LeaveType.Name : string.Empty,
                lb.Year,
                lb.TotalDays,
                lb.UsedDays,
                lb.PendingDays,
                RemainingDays = Math.Max(0, lb.TotalDays - lb.UsedDays - lb.PendingDays),
                lb.CarryOverDays,
                lb.UpdatedAt
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.SuccessResult(result));
    }
}
