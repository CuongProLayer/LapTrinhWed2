using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.Departments;
using ApiDemo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DepartmentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public DepartmentsController(AppDbContext db) => _db = db;

    private static DepartmentResponseDto MapToDto(Department dept, string? managerName = null, int totalMembers = 0) => new()
    {
        Id = dept.Id,
        Name = dept.Name,
        Code = dept.Code,
        Description = dept.Description,
        ManagerId = dept.ManagerId,
        ManagerName = managerName,
        IsActive = dept.IsActive,
        TotalMembers = totalMembers,
        CreatedAt = dept.CreatedAt
    };

    /// <summary>Lấy danh sách tất cả phòng ban.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? isActive)
    {
        var query = _db.Departments
            .Include(d => d.Manager)
            .AsQueryable();

        if (isActive.HasValue)
            query = query.Where(d => d.IsActive == isActive.Value);

        var result = await query
            .OrderBy(d => d.Name)
            .Select(d => new
            {
                d.Id,
                d.Name,
                d.Code,
                d.Description,
                d.IsActive,
                d.CreatedAt,
                Manager = d.Manager == null ? null : new
                {
                    d.Manager.Id,
                    d.Manager.FullName,
                    d.Manager.Email
                },
                EmployeeCount = _db.Users.Count(u => u.DepartmentId == d.Id && u.IsActive)
            })
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>Lấy chi tiết phòng ban và danh sách nhân viên.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var dept = await _db.Departments
            .Include(d => d.Manager)
            .Include(d => d.Users)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (dept is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy phòng ban có Id = {id}."));

        return Ok(new
        {
            dept.Id,
            dept.Name,
            dept.Code,
            dept.Description,
            dept.IsActive,
            dept.CreatedAt,
            Manager = dept.Manager == null ? null : new { dept.Manager.Id, dept.Manager.FullName, dept.Manager.Email },
            Employees = dept.Users.Where(u => u.IsActive).Select(u => new { u.Id, u.FullName, u.Email, u.Role })
        });
    }

    /// <summary>Tạo phòng ban mới (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] DepartmentDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Code) &&
            await _db.Departments.AnyAsync(d => d.Code == dto.Code.Trim()))
            return Conflict(ApiResponseFactory.Failure("Mã phòng ban đã tồn tại."));

        if (dto.ManagerId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.ManagerId.Value))
            return BadRequest(ApiResponseFactory.Failure("Trưởng phòng (ManagerId) không tồn tại."));

        var dept = new Department
        {
            Name = dto.Name.Trim(),
            Code = dto.Code.Trim(),
            Description = dto.Description.Trim(),
            ManagerId = dto.ManagerId,
            IsActive = dto.IsActive,
            CreatedAt = DateTime.Now
        };

        _db.Departments.Add(dept);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = dept.Id }, ApiResponse<DepartmentResponseDto>.SuccessResult(MapToDto(dept), "Tạo phòng ban thành công."));
    }

    /// <summary>Cập nhật phòng ban (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] DepartmentDto dto)
    {
        var dept = await _db.Departments.FindAsync(id);
        if (dept is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy phòng ban có Id = {id}."));

        if (!string.IsNullOrWhiteSpace(dto.Code) &&
            await _db.Departments.AnyAsync(d => d.Code == dto.Code.Trim() && d.Id != id))
            return Conflict(ApiResponseFactory.Failure("Mã phòng ban đã tồn tại."));

        if (dto.ManagerId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.ManagerId.Value))
            return BadRequest(ApiResponseFactory.Failure("Trưởng phòng (ManagerId) không tồn tại."));

        dept.Name = dto.Name.Trim();
        dept.Code = dto.Code.Trim();
        dept.Description = dto.Description.Trim();
        dept.ManagerId = dto.ManagerId;
        dept.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<DepartmentResponseDto>.SuccessResult(MapToDto(dept), "Cập nhật phòng ban thành công."));
    }

    /// <summary>Xóa phòng ban (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var dept = await _db.Departments.Include(d => d.Users).FirstOrDefaultAsync(d => d.Id == id);
        if (dept is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy phòng ban có Id = {id}."));

        if (dept.Users.Any(u => u.IsActive))
            return Conflict(ApiResponseFactory.Failure("Không thể xóa phòng ban vẫn còn nhân viên đang hoạt động. Hãy điều chuyển nhân viên sang phòng ban khác trước."));

        _db.Departments.Remove(dept);
        await _db.SaveChangesAsync();
        return Ok(ApiResponseFactory.Success("Xóa phòng ban thành công."));
    }
}
