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

    public LeaveBalancesController(AppDbContext db, ILeaveBalanceService leaveBalanceService)
    {
        _db = db;
        _leaveBalanceService = leaveBalanceService;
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
                User = lb.User == null ? null : new { lb.User.Id, lb.User.FullName, lb.User.Email, lb.User.Department },
                lb.LeaveTypeId,
                LeaveType = lb.LeaveType == null ? null : new { lb.LeaveType.Id, lb.LeaveType.Name, lb.LeaveType.DefaultDaysPerYear },
                lb.Year,
                lb.TotalDays,
                lb.UsedDays,
                lb.PendingDays,
                RemainingDays = lb.TotalDays - lb.UsedDays - lb.PendingDays,
                lb.CarryOverDays,
                lb.UpdatedAt
            })
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>Lấy số dư phép của một nhân viên (theo năm).</summary>
    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetByUser(int userId, [FromQuery] int? year)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            return NotFound(ApiResponseFactory.Failure($"Không tìm thấy nhân viên có Id = {userId}."));

        var query = _db.LeaveBalances
            .Include(lb => lb.LeaveType)
            .Where(lb => lb.UserId == userId);

        if (year.HasValue)
            query = query.Where(lb => lb.Year == year.Value);

        var result = await query
            .OrderBy(lb => lb.Year)
            .ThenBy(lb => lb.LeaveType!.Name)
            .Select(lb => new
            {
                lb.Id,
                lb.UserId,
                lb.Year,
                LeaveType = new { lb.LeaveType!.Id, lb.LeaveType.Name },
                lb.TotalDays,
                lb.UsedDays,
                lb.PendingDays,
                RemainingDays = lb.TotalDays - lb.UsedDays - lb.PendingDays,
                lb.CarryOverDays,
                lb.UpdatedAt
            })
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>Lấy số dư phép theo Id bản ghi.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var lb = await _db.LeaveBalances
            .Include(x => x.LeaveType)
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (lb is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy LeaveBalance có Id = {id}."));

        return Ok(new
        {
            lb.Id,
            User = new { lb.User!.Id, lb.User.FullName },
            LeaveType = new { lb.LeaveType!.Id, lb.LeaveType.Name },
            lb.Year,
            lb.TotalDays,
            lb.UsedDays,
            lb.PendingDays,
            RemainingDays = lb.TotalDays - lb.UsedDays - lb.PendingDays,
            lb.CarryOverDays,
            lb.UpdatedAt
        });
    }

    /// <summary>Tạo hoặc khởi tạo số dư phép cho nhân viên (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] LeaveBalanceDto dto)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId))
            return BadRequest(ApiResponseFactory.Failure("Nhân viên không tồn tại trong hệ thống."));

        if (!await _db.LeaveTypes.AnyAsync(lt => lt.Id == dto.LeaveTypeId && lt.IsActive))
            return BadRequest(ApiResponseFactory.Failure("Loại nghỉ phép không tồn tại hoặc không còn hiệu lực."));

        bool exists = await _db.LeaveBalances.AnyAsync(lb =>
            lb.UserId == dto.UserId &&
            lb.LeaveTypeId == dto.LeaveTypeId &&
            lb.Year == dto.Year);

        if (exists) return Conflict(ApiResponseFactory.Failure("Bản ghi số dư phép cho nhân viên này đã tồn tại trong năm đó."));

        var balance = new LeaveBalance
        {
            UserId = dto.UserId,
            LeaveTypeId = dto.LeaveTypeId,
            Year = dto.Year,
            TotalDays = dto.TotalDays,
            CarryOverDays = dto.CarryOverDays,
            UsedDays = 0,
            PendingDays = 0,
            UpdatedAt = DateTime.Now
        };

        _db.LeaveBalances.Add(balance);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = balance.Id }, ApiResponse<LeaveBalance>.SuccessResult(balance, "Tạo số dư phép thành công."));
    }

    /// <summary>Cập nhật tổng ngày phép (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] LeaveBalanceDto dto)
    {
        var lb = await _db.LeaveBalances.FindAsync(id);
        if (lb is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy LeaveBalance có Id = {id}."));

        lb.TotalDays = dto.TotalDays;
        lb.CarryOverDays = dto.CarryOverDays;
        lb.UpdatedAt = DateTime.Now;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<LeaveBalance>.SuccessResult(lb, "Cập nhật số dư phép thành công."));
    }

    /// <summary>Cập nhật số ngày đã sử dụng (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPatch("{id:int}/used-days")]
    public async Task<IActionResult> UpdateUsedDays(int id, [FromBody] UpdateLeaveBalanceUsedDto dto)
    {
        var lb = await _db.LeaveBalances.FindAsync(id);
        if (lb is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy LeaveBalance có Id = {id}."));

        if (dto.UsedDays > lb.TotalDays)
            return BadRequest(ApiResponseFactory.Failure("Số ngày đã dùng không được vượt quá tổng ngày phép."));

        lb.UsedDays = dto.UsedDays;
        lb.UpdatedAt = DateTime.Now;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.SuccessResult(new
        {
            lb.Id,
            lb.TotalDays,
            lb.UsedDays,
            RemainingDays = lb.TotalDays - lb.UsedDays - lb.PendingDays,
            lb.UpdatedAt
        }, "Cập nhật số ngày đã dùng thành công."));
    }

    /// <summary>Xóa bản ghi số dư phép (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var lb = await _db.LeaveBalances.FindAsync(id);
        if (lb is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy LeaveBalance có Id = {id}."));

        _db.LeaveBalances.Remove(lb);
        await _db.SaveChangesAsync();
        return Ok(ApiResponseFactory.Success("Xóa bản ghi số dư phép thành công."));
    }
}
