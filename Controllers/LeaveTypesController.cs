using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.LeaveTypes;
using ApiDemo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Route("api/leave-types")]
public class LeaveTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public LeaveTypesController(AppDbContext db) => _db = db;

    private static LeaveTypeResponseDto MapToDto(LeaveType lt) => new()
    {
        Id = lt.Id,
        Name = lt.Name,
        Description = lt.Description,
        DefaultDaysPerYear = lt.DefaultDaysPerYear,
        IsCarryOverAllowed = lt.IsCarryOverAllowed,
        RequiresDocument = lt.RequiresDocument,
        IsActive = lt.IsActive,
        CreatedAt = lt.CreatedAt
    };

    /// <summary>Lấy danh sách tất cả loại nghỉ phép.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? isActive)
    {
        var query = _db.LeaveTypes.AsQueryable();

        if (isActive.HasValue)
            query = query.Where(lt => lt.IsActive == isActive.Value);

        var result = await query
            .OrderBy(lt => lt.Name)
            .Select(lt => new
            {
                lt.Id,
                lt.Name,
                lt.Description,
                lt.DefaultDaysPerYear,
                lt.IsCarryOverAllowed,
                lt.RequiresDocument,
                lt.IsActive,
                lt.CreatedAt
            })
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>Lấy chi tiết một loại nghỉ phép theo Id.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var lt = await _db.LeaveTypes.FindAsync(id);
        if (lt is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy loại nghỉ phép có Id = {id}."));
        return Ok(ApiResponse<LeaveTypeResponseDto>.SuccessResult(MapToDto(lt)));
    }

    /// <summary>Tạo loại nghỉ phép mới (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] LeaveTypeDto dto)
    {
        if (await _db.LeaveTypes.AnyAsync(lt => lt.Name == dto.Name.Trim()))
            return Conflict(ApiResponseFactory.Failure("Tên loại nghỉ phép đã tồn tại."));

        var leaveType = new LeaveType
        {
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim(),
            DefaultDaysPerYear = dto.DefaultDaysPerYear,
            IsCarryOverAllowed = dto.IsCarryOverAllowed,
            RequiresDocument = dto.RequiresDocument,
            IsActive = dto.IsActive,
            CreatedAt = DateTime.Now
        };

        _db.LeaveTypes.Add(leaveType);
        await _db.SaveChangesAsync();

        // Tự động khởi tạo LeaveBalances cho tất cả nhân sự đang hoạt động nếu loại phép có hạn mức
        if (leaveType.DefaultDaysPerYear > 0)
        {
            var currentYear = DateTime.Now.Year;
            var activeUsers = await _db.Users.Where(u => u.IsActive).ToListAsync();
            foreach (var u in activeUsers)
            {
                if (!await _db.LeaveBalances.AnyAsync(b => b.UserId == u.Id && b.LeaveTypeId == leaveType.Id && b.Year == currentYear))
                {
                    _db.LeaveBalances.Add(new LeaveBalance
                    {
                        UserId = u.Id,
                        LeaveTypeId = leaveType.Id,
                        Year = currentYear,
                        TotalDays = leaveType.DefaultDaysPerYear,
                        UsedDays = 0,
                        PendingDays = 0,
                        CarryOverDays = 0,
                        UpdatedAt = DateTime.Now
                    });
                }
            }
            await _db.SaveChangesAsync();
        }

        return CreatedAtAction(nameof(GetById), new { id = leaveType.Id }, ApiResponse<LeaveTypeResponseDto>.SuccessResult(MapToDto(leaveType), "Tạo loại nghỉ phép thành công."));
    }

    /// <summary>Cập nhật loại nghỉ phép (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] LeaveTypeDto dto)
    {
        var lt = await _db.LeaveTypes.FindAsync(id);
        if (lt is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy loại nghỉ phép có Id = {id}."));

        if (await _db.LeaveTypes.AnyAsync(x => x.Name == dto.Name.Trim() && x.Id != id))
            return Conflict(ApiResponseFactory.Failure("Tên loại nghỉ phép đã tồn tại."));

        lt.Name = dto.Name.Trim();
        lt.Description = dto.Description.Trim();
        lt.DefaultDaysPerYear = dto.DefaultDaysPerYear;
        lt.IsCarryOverAllowed = dto.IsCarryOverAllowed;
        lt.RequiresDocument = dto.RequiresDocument;
        lt.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<LeaveTypeResponseDto>.SuccessResult(MapToDto(lt), "Cập nhật loại nghỉ phép thành công."));
    }

    /// <summary>Xóa loại nghỉ phép (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var lt = await _db.LeaveTypes.FindAsync(id);
        if (lt is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy loại nghỉ phép có Id = {id}."));

        bool hasRequests = await _db.LeaveRequests.AnyAsync(r => r.LeaveTypeId == id);
        if (hasRequests) return Conflict(ApiResponseFactory.Failure("Không thể xóa loại nghỉ phép đang được sử dụng trong các đơn nghỉ phép."));

        _db.LeaveTypes.Remove(lt);
        await _db.SaveChangesAsync();
        return Ok(ApiResponseFactory.Success("Xóa loại nghỉ phép thành công."));
    }
}
