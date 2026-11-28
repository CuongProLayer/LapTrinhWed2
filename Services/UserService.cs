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

    public UserService(IUnitOfWork uow, INotificationSender notificationSender)
    {
        _uow = uow;
        _notificationSender = notificationSender;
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

        // Băm mật khẩu bằng thư viện BCrypt.Net-Next
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.Password.Trim());

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Username = string.IsNullOrWhiteSpace(dto.FullName) ? email : dto.FullName.Trim(),
            Email = email,
            Password = hashedPassword,
            Role = string.IsNullOrWhiteSpace(dto.Role) ? UserRoles.Employee : dto.Role.Trim(),
            Department = departmentName,
            DepartmentId = dto.DepartmentId,
            LeaveDays = dto.LeaveDays > 0 ? dto.LeaveDays : 12,
            IsActive = true,
            MustChangePassword = true,
            CreatedAt = DateTime.Now
        };

        // Sử dụng Database Transaction để đồng thời tạo User và khởi tạo LeaveBalances năm hiện tại
        using var tx = await _uow.BeginTransactionAsync();
        try
        {
            await _uow.Context.Users.AddAsync(user);
            await _uow.SaveChangesAsync();

            // Tự động khởi tạo số dư phép (LeaveBalances) năm hiện tại cho nhân sự mới
            var currentYear = DateTime.Now.Year;
            var leaveTypesWithQuota = await _uow.Context.LeaveTypes
                .Where(lt => lt.IsActive && lt.DefaultDaysPerYear > 0)
                .ToListAsync();

            foreach (var lt in leaveTypesWithQuota)
            {
                var balance = new LeaveBalance
                {
                    UserId = user.Id,
                    LeaveTypeId = lt.Id,
                    Year = currentYear,
                    TotalDays = lt.DefaultDaysPerYear,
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
            user.Password = BCrypt.Net.BCrypt.HashPassword(dto.Password.Trim());
        }

        await _uow.SaveChangesAsync();
        return MapToResponseDto(user);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        // Kiểm tra xem nhân sự có đơn nghỉ phép không trước khi xóa
        var hasLeaveRequests = await _uow.Context.LeaveRequests.AnyAsync(r => r.UserId == id);
        if (hasLeaveRequests)
        {
            throw new BadRequestException("Không thể xóa nhân sự đã có đơn nghỉ phép trong hệ thống. Bạn có thể vô hiệu hóa tài khoản bằng cách chuyển trạng thái IsActive = false.");
        }

        return await _uow.Users.DeleteAsync(id);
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

        // Băm mật khẩu mới bằng BCrypt
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword.Trim());
        user.Password = hashedPassword;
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
