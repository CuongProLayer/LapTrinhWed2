using ApiDemo.Data;
using ApiDemo.DTOs;
using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.Users;
using ApiDemo.Exceptions;
using ApiDemo.Models;
using ApiDemo.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ApiDemo.Services;

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly INotificationSender _notificationSender;
    private readonly IAuditLogService _auditLogService;

    public UserService(
        IUnitOfWork uow,
        INotificationSender notificationSender,
        IAuditLogService auditLogService)
    {
        _uow = uow;
        _notificationSender = notificationSender;
        _auditLogService = auditLogService;
    }

    public async Task<PagedResult<UserResponseDto>> GetAllAsync(UserQueryParameters queryParams)
    {
        var pagedUsers = await _uow.Users.GetAllAsync(queryParams);

        var mappedItems = pagedUsers.Items.Select(MapToResponseDto).ToList();

        return new PagedResult<UserResponseDto>(
            mappedItems,
            pagedUsers.TotalCount,
            pagedUsers.PageNumber,
            pagedUsers.PageSize
        );
    }

    public async Task<UserResponseDto?> GetByIdAsync(int id)
    {
        var user = await _uow.Users.GetByIdAsync(id);
        if (user is null)
        {
            throw new NotFoundException($"Không tìm thấy người dùng có Id = {id}.");
        }
        return MapToResponseDto(user);
    }

    public async Task<UserResponseDto> CreateAsync(UserDto dto)
    {
        var email = dto.Email.Trim();
        if (await _uow.Users.ExistsByEmailAsync(email))
        {
            throw new ConflictException("Email đã được sử dụng bởi nhân sự khác.");
        }

        if (string.IsNullOrWhiteSpace(dto.Password))
        {
            throw new BadRequestException("Mật khẩu không được để trống khi tạo tài khoản nhân sự mới.");
        }

        string departmentName = dto.Department?.Trim() ?? string.Empty;
        if (dto.DepartmentId.HasValue)
        {
            var dept = await _uow.Context.Departments.FindAsync(dto.DepartmentId.Value);
            if (dept == null)
            {
                throw new BadRequestException("Phòng ban (DepartmentId) không tồn tại trong hệ thống.");
            }
            departmentName = dept.Name;
        }

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Username = string.IsNullOrWhiteSpace(dto.FullName) ? email : dto.FullName.Trim(),
            Email = email,
            Password = dto.Password.Trim(), // Lưu trực tiếp để hiển thị dễ đọc trong Database SSMS
            Role = string.IsNullOrWhiteSpace(dto.Role) ? UserRoles.Employee : dto.Role.Trim(),
            Department = departmentName,
            DepartmentId = dto.DepartmentId,
            LeaveDays = dto.LeaveDays > 0 ? dto.LeaveDays : 12,
            IsActive = true,
            MustChangePassword = false,
            CreatedAt = DateTime.Now
        };

        // Sử dụng Database Transaction để đồng thời tạo User và khởi tạo LeaveBalances năm hiện tại
        using var tx = await _uow.BeginTransactionAsync();
        try
        {
            await _uow.Context.Users.AddAsync(user);
            await _uow.SaveChangesAsync();

            // Tự động khởi tạo duy nhất 1 bản ghi LeaveBalance (Quỹ chung 12 ngày/năm) cho nhân sự mới
            var currentYear = DateTime.Now.Year;
            var defaultLeaveType = await _uow.Context.LeaveTypes
                .OrderBy(lt => lt.Id)
                .FirstOrDefaultAsync(lt => lt.IsActive) ?? await _uow.Context.LeaveTypes.FirstOrDefaultAsync();

            if (defaultLeaveType != null)
            {
                var balance = new LeaveBalance
                {
                    UserId = user.Id,
                    LeaveTypeId = defaultLeaveType.Id,
                    Year = currentYear,
                    TotalDays = 12m,
                    UsedDays = 0,
                    PendingDays = 0,
                    CarryOverDays = 0,
                    UpdatedAt = DateTime.Now
                };
                await _uow.Context.LeaveBalances.AddAsync(balance);
            }

            await _uow.SaveChangesAsync();
            await _uow.CommitAsync();
        }
        catch
        {
            await _uow.RollbackAsync();
            throw;
        }

        await _uow.Context.Entry(user).Reference(u => u.DepartmentNav).LoadAsync();

        await _auditLogService.LogAsync(
            "CREATE_USER",
            "User",
            user.Id,
            $"Tạo tài khoản nhân sự mới: {user.FullName} ({user.Email}) - Phòng ban: {user.Department} - Vai trò: {user.Role}");

        return MapToResponseDto(user);
    }

    public async Task<UserResponseDto?> UpdateAsync(int id, UserDto dto)
    {
        var user = await _uow.Context.Users
            .Include(u => u.DepartmentNav)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user is null) return null;

        var email = dto.Email.Trim();
        if (await _uow.Context.Users.AnyAsync(u => u.Email == email && u.Id != id))
        {
            throw new ConflictException("Email đã được sử dụng bởi nhân sự khác.");
        }

        if (dto.DepartmentId.HasValue)
        {
            var dept = await _uow.Context.Departments.FindAsync(dto.DepartmentId.Value);
            if (dept == null)
            {
                throw new BadRequestException("Phòng ban không tồn tại trong hệ thống.");
            }
            user.Department = dept.Name;
            user.DepartmentId = dept.Id;
        }
        else if (!string.IsNullOrWhiteSpace(dto.Department))
        {
            user.Department = dto.Department.Trim();
        }

        user.FullName = dto.FullName.Trim();
        user.Username = dto.FullName.Trim();
        user.Email = email;
        user.Role = dto.Role.Trim();
        user.LeaveDays = dto.LeaveDays;
        user.IsActive = dto.IsActive;

        // Chỉ cập nhật mật khẩu nếu có truyền vào
        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            user.Password = dto.Password.Trim();
        }

        await _uow.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "UPDATE_USER",
            "User",
            user.Id,
            $"Cập nhật thông tin nhân sự: {user.FullName} ({user.Email})");

        return MapToResponseDto(user);
    }

    /// <summary>
    /// Xóa mềm (Soft Delete / Vô hiệu hóa) nhân sự: Chuyển IsActive = false, DeletedAt, thu hồi RefreshToken, hủy đơn Pending và hoàn phép.
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _uow.Context.Users.FindAsync(id);
        if (user is null)
        {
            throw new NotFoundException($"Không tìm thấy người dùng có Id = {id}.");
        }

        user.IsActive = false;
        user.DeletedAt = DateTime.UtcNow;

        // Thu hồi toàn bộ RefreshToken đang hoạt động của user đó để buộc đăng xuất
        var activeTokens = await _uow.Context.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync();
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        // Tự động hủy các đơn xin nghỉ ở trạng thái Pending và hoàn trả PendingDays trong LeaveBalances
        var pendingRequests = await _uow.Context.LeaveRequests
            .Where(r => r.UserId == id && r.Status == "Pending")
            .ToListAsync();

        foreach (var req in pendingRequests)
        {
            req.Status = "Cancelled";
            req.ReviewedAt = DateTime.Now;
            req.ReviewNote = "Hủy tự động do tài khoản bị vô hiệu hóa";

            var balance = await _uow.Context.LeaveBalances
                .FirstOrDefaultAsync(b => b.UserId == id && b.Year == req.StartDate.Year);
            if (balance != null)
            {
                balance.PendingDays = Math.Max(0, balance.PendingDays - req.TotalDays);
                balance.UpdatedAt = DateTime.Now;
            }
        }

        await _uow.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "DEACTIVATE_USER",
            "User",
            user.Id,
            $"Vô hiệu hóa tài khoản nhân sự: {user.FullName} ({user.Email})");

        return true;
    }

    /// <summary>
    /// Khôi phục (Restore) tài khoản nhân sự đã bị vô hiệu hóa.
    /// </summary>
    public async Task<bool> RestoreAsync(int id)
    {
        var user = await _uow.Context.Users.FindAsync(id);
        if (user is null)
        {
            throw new NotFoundException($"Không tìm thấy người dùng có Id = {id}.");
        }

        user.IsActive = true;
        user.DeletedAt = null;

        await _uow.SaveChangesAsync();

        await _auditLogService.LogAsync(
            "RESTORE_USER",
            "User",
            user.Id,
            $"Khôi phục tài khoản nhân sự: {user.FullName} ({user.Email})");

        return true;
    }

    public async Task<bool> ResetPasswordAsync(int id, AdminResetPasswordDto dto, int currentAdminId)
    {
        var user = await _uow.Context.Users.FindAsync(id);
        if (user is null)
        {
            throw new NotFoundException($"Không tìm thấy người dùng có Id = {id}.");
        }

        if (id == currentAdminId)
        {
            throw new BadRequestException("Bạn không thể tự reset mật khẩu của chính mình qua chức năng quản trị. Vui lòng sử dụng tính năng Đổi mật khẩu cá nhân.");
        }

        // Lưu mật khẩu mới trực tiếp (dễ đọc trong Database SSMS)
        user.Password = dto.NewPassword.Trim();
        user.MustChangePassword = dto.MustChangePassword;

        // Thu hồi toàn bộ RefreshToken đang hoạt động của user đó để buộc đăng nhập lại
        var activeTokens = await _uow.Context.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync();
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        // Tạo thông báo hệ thống cho nhân sự
        var notification = new Notification
        {
            UserId = user.Id,
            Title = "Mật khẩu đã được cấp lại",
            Message = "Mật khẩu tài khoản của bạn đã được quản trị viên cấp lại. Vui lòng đăng nhập bằng mật khẩu mới và đổi mật khẩu.",
            Type = "System",
            IsRead = false,
            CreatedAt = DateTime.Now
        };
        await _uow.Context.Notifications.AddAsync(notification);

        await _uow.SaveChangesAsync();

        // Ghi Audit Log
        await _auditLogService.LogAsync(
            "RESET_PASSWORD",
            "User",
            user.Id,
            $"Quản trị viên cấp lại mật khẩu cho nhân sự: {user.FullName} ({user.Email})");

        // Gửi thông báo SignalR real-time nếu nhân sự đang online
        try
        {
            await _notificationSender.SendToUserAsync(user.Id, notification.Title, notification.Message);
        }
        catch
        {
            // Bỏ qua lỗi gửi SignalR nếu user đang offline
        }

        return true;
    }

    private static UserResponseDto MapToResponseDto(User u) => new()
    {
        Id = u.Id,
        Username = string.IsNullOrEmpty(u.Username) ? u.FullName : u.Username,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        Department = u.Department,
        DepartmentId = u.DepartmentId,
        DepartmentNav = u.DepartmentNav != null ? new
        {
            u.DepartmentNav.Id,
            u.DepartmentNav.Name,
            u.DepartmentNav.Code
        } : null,
        LeaveDays = u.LeaveDays,
        IsActive = u.IsActive,
        MustChangePassword = u.MustChangePassword,
        CreatedAt = u.CreatedAt
    };
}
