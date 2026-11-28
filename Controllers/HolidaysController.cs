using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.Models;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class HolidaysController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IAuditLogService _auditLogService;

    public HolidaysController(AppDbContext db, IAuditLogService auditLogService)
    {
        _db = db;
        _auditLogService = auditLogService;
    }

    /// <summary>Lấy danh sách ngày lễ (lọc theo năm, loại).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? year, [FromQuery] string? type, [FromQuery] bool? isActive)
    {
        var query = _db.Holidays.AsQueryable();

        if (year.HasValue)
            query = query.Where(h => h.Year == year.Value || h.Year == null || h.Date.Year == year.Value);

        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(h => h.Type == type);

        if (isActive.HasValue)
            query = query.Where(h => h.IsActive == isActive.Value);

        var result = await query
            .OrderBy(h => h.Date)
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>Lấy chi tiết ngày lễ theo Id.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var holiday = await _db.Holidays.FindAsync(id);
        if (holiday is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy ngày lễ có Id = {id}."));
        return Ok(ApiResponse<Holiday>.SuccessResult(holiday));
    }

    /// <summary>Kiểm tra một ngày có phải ngày lễ không.</summary>
    [HttpGet("check")]
    public async Task<IActionResult> CheckDate([FromQuery] DateTime date)
    {
        var isHoliday = await _db.Holidays.AnyAsync(h =>
            h.IsActive &&
            h.Date.Month == date.Month &&
            h.Date.Day == date.Day &&
            (h.Year == null || h.Year == date.Year));

        return Ok(new { date = date.ToString("yyyy-MM-dd"), isHoliday });
    }

    /// <summary>Tạo ngày lễ mới (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] HolidayDto dto)
    {
        var holiday = new Holiday
        {
            Name = dto.Name.Trim(),
            Date = dto.Date.Date,
            Year = dto.Year,
            Type = dto.Type.Trim(),
            Note = dto.Note.Trim(),
            IsActive = dto.IsActive,
            CreatedAt = DateTime.Now
        };

        _db.Holidays.Add(holiday);
        await _db.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "CREATE_HOLIDAY",
            "Holiday",
            holiday.Id,
            $"Thêm mới ngày lễ: {holiday.Name} ({holiday.Date:dd/MM/yyyy})");

        return CreatedAtAction(nameof(GetById), new { id = holiday.Id }, ApiResponse<Holiday>.SuccessResult(holiday, "Tạo ngày lễ thành công."));
    }

    /// <summary>Cập nhật ngày lễ (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] HolidayDto dto)
    {
        var holiday = await _db.Holidays.FindAsync(id);
        if (holiday is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy ngày lễ có Id = {id}."));

        holiday.Name = dto.Name.Trim();
        holiday.Date = dto.Date.Date;
        holiday.Year = dto.Year;
        holiday.Type = dto.Type.Trim();
        holiday.Note = dto.Note.Trim();
        holiday.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "UPDATE_HOLIDAY",
            "Holiday",
            holiday.Id,
            $"Cập nhật ngày lễ: {holiday.Name} ({holiday.Date:dd/MM/yyyy})");

        return Ok(ApiResponse<Holiday>.SuccessResult(holiday, "Cập nhật ngày lễ thành công."));
    }

    /// <summary>Xóa ngày lễ (Admin / HR).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var holiday = await _db.Holidays.FindAsync(id);
        if (holiday is null) return NotFound(ApiResponseFactory.Failure($"Không tìm thấy ngày lễ có Id = {id}."));

        _db.Holidays.Remove(holiday);
        await _db.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "DELETE_HOLIDAY",
            "Holiday",
            id,
            $"Xóa ngày lễ: {holiday.Name} ({holiday.Date:dd/MM/yyyy})");

        return Ok(ApiResponseFactory.Success("Xóa ngày lễ thành công."));
    }
}
