using System.Security.Claims;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.LeaveRequests;
using ApiDemo.Models;
using ApiDemo.Repositories;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Route("api/leave-requests")]
public class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _leaveService;
    private readonly IFileService _fileService;
    private readonly IUnitOfWork _uow;
    private readonly IAuditLogService _auditLogService;

    public LeaveRequestsController(
        ILeaveRequestService leaveService,
        IFileService fileService,
        IUnitOfWork uow,
        IAuditLogService auditLogService)
    {
        _leaveService = leaveService;
        _fileService = fileService;
        _uow = uow;
        _auditLogService = auditLogService;
    }

    /// <summary>
    /// Upload file minh chứng đơn xin nghỉ phép (.jpg, .png, .pdf, tối đa 5MB).
    /// </summary>
    [HttpPost("upload-attachment")]
    public async Task<IActionResult> UploadAttachment(IFormFile? file)
    {
        file ??= Request.HasFormContentType ? Request.Form.Files.FirstOrDefault() : null;
        if (file == null)
        {
            return BadRequest(ApiResponseFactory.Failure("Vui lòng chọn file minh chứng cần upload."));
        }

        var fileUrl = await _fileService.UploadLeaveAttachmentAsync(file);
        return Ok(ApiResponse<object>.SuccessResult(new
        {
            fileUrl,
            fileName = file.FileName,
            fileSize = file.Length
        }, "Upload file minh chứng thành công."));
    }

    /// <summary>
    /// Tính số ngày nghỉ thực tế: Tự động bỏ qua Thứ 7, Chủ Nhật và các ngày trong bảng Holidays (hỗ trợ nghỉ nửa ngày 0.5).
    /// </summary>
    [HttpPost("calculate-days")]
    public async Task<IActionResult> CalculateDays([FromBody] CalculateLeaveDaysDto dto)
    {
        var result = await _leaveService.CalculateDaysAsync(dto, User);
        return Ok(ApiResponse<LeaveDaysCalculationResultDto>.SuccessResult(result, "Tính số ngày nghỉ thành công."));
    }

    /// <summary>
    /// Lấy danh sách đơn nghỉ phép có hỗ trợ phân trang &amp; lọc (Áp dụng phân quyền: Employee chỉ xem đơn của mình, Manager xem đơn phòng ban, HR/Admin xem toàn bộ).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetRequests([FromQuery] LeaveRequestQueryParameters queryParams)
    {
        var result = await _leaveService.GetAllAsync(queryParams, User);
        return Ok(result);
    }

    /// <summary>
    /// Lấy chi tiết đơn xin nghỉ phép theo Id.
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetRequest(int id)
    {
        var result = await _leaveService.GetByIdAsync(id, User);
        return Ok(ApiResponse<LeaveRequestResponseDto>.SuccessResult(result));
    }

    /// <summary>
    /// Tạo đơn xin nghỉ phép mới (Chống trùng lịch, kiểm tra số dư phép trong Transaction).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateRequest([FromBody] CreateLeaveRequestDto request)
    {
        var result = await _leaveService.CreateAsync(request, User);
        return CreatedAtAction(nameof(GetRequest), new { id = result.Id }, ApiResponse<LeaveRequestResponseDto>.SuccessResult(result, "Tạo đơn xin nghỉ phép thành công!"));
    }

    /// <summary>
    /// Phê duyệt đơn nghỉ phép (Chỉ Manager phòng ban hoặc HR/Admin).
    /// </summary>
    [Authorize(Roles = "Manager,HR,Admin")]
    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] UpdateLeaveRequestStatusDto? dto)
    {
        var reviewerId = GetCurrentUserId();
        var result = await _leaveService.ApproveAsync(id, reviewerId, dto?.ReviewNote, User);

        await _auditLogService.LogAsync(
            "APPROVE_LEAVE",
            "LeaveRequest",
            result.Id,
            $"Phê duyệt đơn xin nghỉ phép #{result.Id} của nhân sự {result.EmployeeName} ({result.TotalDays} ngày)",
            "Pending",
            "Approved");

        return Ok(ApiResponse<LeaveRequestResponseDto>.SuccessResult(result, "Phê duyệt đơn nghỉ phép thành công."));
    }

    /// <summary>
    /// Từ chối đơn nghỉ phép (Bắt buộc có ReviewNote - Chỉ Manager phòng ban hoặc HR/Admin).
    /// </summary>
    [Authorize(Roles = "Manager,HR,Admin")]
    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] UpdateLeaveRequestStatusDto dto)
    {
        var reviewerId = GetCurrentUserId();
        var result = await _leaveService.RejectAsync(id, reviewerId, dto.ReviewNote ?? string.Empty, User);

        await _auditLogService.LogAsync(
            "REJECT_LEAVE",
            "LeaveRequest",
            result.Id,
            $"Từ chối đơn xin nghỉ phép #{result.Id} của nhân sự {result.EmployeeName}. Lý do: {dto.ReviewNote}",
            "Pending",
            "Rejected");

        return Ok(ApiResponse<LeaveRequestResponseDto>.SuccessResult(result, "Từ chối đơn nghỉ phép thành công."));
    }

    /// <summary>
    /// Nhân viên tự hủy đơn nghỉ phép của mình khi còn ở trạng thái Pending.
    /// </summary>
    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _leaveService.CancelAsync(id, User);

        await _auditLogService.LogAsync(
            "CANCEL_LEAVE",
            "LeaveRequest",
            result.Id,
            $"Hủy đơn xin nghỉ phép #{result.Id} của nhân sự {result.EmployeeName}",
            "Pending",
            "Cancelled");

        return Ok(ApiResponse<LeaveRequestResponseDto>.SuccessResult(result, "Hủy đơn nghỉ phép thành công."));
    }

    /// <summary>
    /// API duyệt/từ chối/hủy tổng hợp tương thích ngược (PATCH status).
    /// </summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] LeaveRequestStatusDto request)
    {
        var reviewerId = request.ApprovedBy > 0 ? request.ApprovedBy.Value : GetCurrentUserId();
        var status = request.Status?.Trim() ?? string.Empty;

        LeaveRequestResponseDto result;
        if (status.Equals("Approved", StringComparison.OrdinalIgnoreCase))
        {
            result = await _leaveService.ApproveAsync(id, reviewerId, request.ReviewNote, User);
            await _auditLogService.LogAsync("APPROVE_LEAVE", "LeaveRequest", result.Id, $"Phê duyệt đơn #{result.Id} ({result.TotalDays} ngày)", "Pending", "Approved");
        }
        else if (status.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
        {
            result = await _leaveService.RejectAsync(id, reviewerId, request.ReviewNote ?? "Từ chối", User);
            await _auditLogService.LogAsync("REJECT_LEAVE", "LeaveRequest", result.Id, $"Từ chối đơn #{result.Id}. Lý do: {request.ReviewNote}", "Pending", "Rejected");
        }
        else if (status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
        {
            result = await _leaveService.CancelAsync(id, User);
            await _auditLogService.LogAsync("CANCEL_LEAVE", "LeaveRequest", result.Id, $"Hủy đơn #{result.Id}", "Pending", "Cancelled");
        }
        else
        {
            return BadRequest(ApiResponseFactory.Failure("Trạng thái cập nhật không hợp lệ. Chỉ chấp nhận Approved, Rejected hoặc Cancelled."));
        }

        return Ok(ApiResponse<LeaveRequestResponseDto>.SuccessResult(result, $"Cập nhật trạng thái '{status}' thành công."));
    }

    /// <summary>
    /// Lấy thông tin tóm tắt của nhân viên (dành cho Profile và thống kê phép năm).
    /// </summary>
    [HttpGet("employee-summary/{userId:int}")]
    public async Task<IActionResult> GetEmployeeSummary(int userId, [FromQuery] int? year = null)
    {
        var user = await _uow.Context.Users
            .Include(u => u.DepartmentNav)
                .ThenInclude(d => d!.Manager)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            user = await _uow.Context.Users.Include(u => u.DepartmentNav).FirstOrDefaultAsync();
            if (user == null) return NotFound(ApiResponseFactory.Failure("Chưa có dữ liệu người dùng."));
        }

        var targetYear = year ?? DateTime.Now.Year;
        var balances = await _uow.LeaveBalances.GetByUserIdAndYearAsync(user.Id, targetYear);

        var balance = balances.FirstOrDefault();
        bool isInitialized = balance != null;
        decimal totalDays = balance?.TotalDays ?? 12m;
        decimal usedDays = balance?.UsedDays ?? 0m;
        decimal pendingDays = balance?.PendingDays ?? 0m;
        decimal remainingDays = Math.Max(0m, totalDays - usedDays - pendingDays);

        string managerName = user.DepartmentNav?.Manager?.FullName ?? "Ban Quản lý";

        return Ok(ApiResponse<object>.SuccessResult(new
        {
            id = user.Id,
            code = $"NV{657912330 + user.Id}",
            fullName = user.FullName,
            status = "Đang làm việc",
            department = user.DepartmentNav?.Name ?? user.Department,
            position = user.Role,
            email = user.Email,
            manager = managerName,
            isInitialized,
            stats = new
            {
                year = targetYear,
                isInitialized,
                annualRemaining = remainingDays,
                annualTotal = totalDays,
                annualUsed = usedDays,
                annualPending = pendingDays,
                remainingDays = remainingDays,
                totalDays = totalDays,
                usedDays = usedDays,
                pendingDays = pendingDays,
                sickUsed = 0,
                unpaidUsed = 0
            }
        }));
    }

    private int GetCurrentUserId()
    {
        var idStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? User.FindFirst("sub")?.Value
                 ?? "0";
        _ = int.TryParse(idStr, out var id);
        return id;
    }
}
