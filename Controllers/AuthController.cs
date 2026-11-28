using ApiDemo.Data;
using ApiDemo.DTOs.Auth;
using ApiDemo.DTOs.Common;
using ApiDemo.Models;
using ApiDemo.Repositories;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIdemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUnitOfWork _uow;
    private readonly JwtTokenService _jwtTokenService;

    public AuthController(IUnitOfWork uow, JwtTokenService jwtTokenService)
    {
        _uow = uow;
        _jwtTokenService = jwtTokenService;
    }

    /// <summary>Đăng ký tài khoản mới (Chỉ dành cho Admin/HR, hoặc sử dụng POST /api/users).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto request)
    {
        if (await _uow.Users.ExistsByEmailAsync(request.Email.Trim()))
        {
            return Conflict(ApiResponseFactory.Failure("Email đã được sử dụng."));
        }

        var department = request.Department?.Trim() ?? "General";
        if (request.DepartmentId.HasValue)
        {
            var dept = await _uow.Context.Departments.FindAsync(request.DepartmentId.Value);
            if (dept != null)
            {
                department = dept.Name;
            }
        }

        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password.Trim());

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Username = request.FullName.Trim(),
            Email = request.Email.Trim(),
            Password = hashedPassword,
            Department = department,
            DepartmentId = request.DepartmentId,
            Role = string.IsNullOrWhiteSpace(request.Role) ? UserRoles.Employee : request.Role.Trim(),
            LeaveDays = 12,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        await _uow.Users.CreateAsync(user);

        return CreatedAtAction(
            nameof(UsersController.GetById),
            "Users",
            new { id = user.Id },
            ApiResponse<object>.SuccessResult(new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.Department,
                user.DepartmentId,
                user.LeaveDays,
                user.IsActive,
                user.CreatedAt,
                mustChangePassword = user.MustChangePassword
            }, "Tạo tài khoản thành công.")
        );
    }

    /// <summary>Đăng nhập và nhận Access Token + Refresh Token.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto request)
    {
        var email = request.Email.Trim();
        var user = await _uow.Context.Users
            .Include(u => u.DepartmentNav)
            .SingleOrDefaultAsync(u => u.Email == email);

        if (user is null || !user.IsActive)
        {
            return Unauthorized(ApiResponseFactory.Failure("Email hoặc mật khẩu không chính xác hoặc tài khoản đã bị vô hiệu hóa."));
        }

        bool isPasswordValid = false;
        try
        {
            isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.Password);
        }
        catch
        {
            // Trường hợp dữ liệu cũ là plain text: kiểm tra và tự động nâng cấp sang BCrypt hash
            isPasswordValid = (user.Password == request.Password);
            if (isPasswordValid)
            {
                user.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
                await _uow.SaveChangesAsync();
            }
        }

        if (!isPasswordValid)
        {
            return Unauthorized(ApiResponseFactory.Failure("Email hoặc mật khẩu không chính xác."));
        }

        var token = _jwtTokenService.GenerateToken(user);
        var refreshToken = _jwtTokenService.GenerateRefreshToken(user.Id);

        await _uow.RefreshTokens.AddAsync(refreshToken);
        await _uow.SaveChangesAsync();

        var response = new AuthResponseDto
        {
            Token = token,
            RefreshToken = refreshToken.Token,
            RefreshTokenExpiresAt = refreshToken.ExpiresAt,
            User = new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.Department,
                user.DepartmentId,
                user.LeaveDays,
                user.IsActive,
                user.CreatedAt,
                mustChangePassword = user.MustChangePassword
            }
        };

        return Ok(ApiResponse<AuthResponseDto>.SuccessResult(response, "Đăng nhập thành công."));
    }

    /// <summary>Cấp lại Access Token mới bằng Refresh Token hợp lệ.</summary>
    [AllowAnonymous]
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto request)
    {
        var existingToken = await _uow.RefreshTokens.GetByTokenAsync(request.RefreshToken);
        if (existingToken == null || !existingToken.IsActive)
        {
            return Unauthorized(ApiResponseFactory.Failure("Refresh token không hợp lệ hoặc đã hết hạn."));
        }

        var user = existingToken.User;
        if (user == null)
        {
            return Unauthorized(ApiResponseFactory.Failure("Không tìm thấy người dùng sở hữu token."));
        }

        // Đánh dấu token cũ đã thu hồi (Rotation)
        existingToken.RevokedAt = DateTime.UtcNow;

        // Sinh cặp token mới
        var newAccessToken = _jwtTokenService.GenerateToken(user);
        var newRefreshToken = _jwtTokenService.GenerateRefreshToken(user.Id);
        existingToken.ReplacedByToken = newRefreshToken.Token;

        await _uow.RefreshTokens.AddAsync(newRefreshToken);
        await _uow.SaveChangesAsync();

        var response = new AuthResponseDto
        {
            Token = newAccessToken,
            RefreshToken = newRefreshToken.Token,
            RefreshTokenExpiresAt = newRefreshToken.ExpiresAt,
            User = new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.Department,
                user.DepartmentId,
                user.LeaveDays,
                user.IsActive,
                user.CreatedAt,
                mustChangePassword = user.MustChangePassword
            }
        };

        return Ok(ApiResponse<AuthResponseDto>.SuccessResult(response, "Cấp lại token thành công."));
    }

    /// <summary>Thu hồi Refresh Token (Đăng xuất).</summary>
    [Authorize]
    [HttpPost("revoke-token")]
    public async Task<IActionResult> RevokeToken([FromBody] RefreshTokenRequestDto request)
    {
        var existingToken = await _uow.RefreshTokens.GetByTokenAsync(request.RefreshToken);
        if (existingToken == null)
        {
            return NotFound(ApiResponseFactory.Failure("Không tìm thấy Refresh token."));
        }

        existingToken.RevokedAt = DateTime.UtcNow;
        _uow.RefreshTokens.Update(existingToken);
        await _uow.SaveChangesAsync();

        return Ok(ApiResponseFactory.Success<object?>(null, "Thu hồi token thành công (Đã đăng xuất)."));
    }

    /// <summary>Nhân viên tự đổi mật khẩu (Bắt buộc đăng nhập lại).</summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
    {
        var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? User.FindFirst("sub")?.Value;

        if (!int.TryParse(idClaim, out var userId) || userId <= 0)
        {
            return Unauthorized(ApiResponseFactory.Failure("Không xác định được danh tính người dùng từ token."));
        }

        var user = await _uow.Context.Users.FindAsync(userId);
        if (user == null || !user.IsActive)
        {
            return NotFound(ApiResponseFactory.Failure("Người dùng không tồn tại hoặc tài khoản đã bị vô hiệu hóa."));
        }

        // Kiểm tra mật khẩu hiện tại bằng BCrypt
        bool isOldValid = false;
        try
        {
            isOldValid = BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.Password);
        }
        catch
        {
            isOldValid = (user.Password == request.CurrentPassword);
        }

        if (!isOldValid)
        {
            return BadRequest(ApiResponseFactory.Failure("Mật khẩu hiện tại không chính xác."));
        }

        if (request.NewPassword.Trim() == request.CurrentPassword.Trim())
        {
            return BadRequest(ApiResponseFactory.Failure("Mật khẩu mới không được trùng với mật khẩu hiện tại."));
        }

        // Băm mật khẩu mới bằng BCrypt và cập nhật MustChangePassword = false
        user.Password = BCrypt.Net.BCrypt.HashPassword(request.NewPassword.Trim());
        user.MustChangePassword = false;

        // Thu hồi toàn bộ RefreshToken đang hoạt động của user đó để bảo mật
        var activeTokens = await _uow.Context.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync();
        foreach (var rt in activeTokens)
        {
            rt.RevokedAt = DateTime.UtcNow;
        }

        await _uow.SaveChangesAsync();

        return Ok(ApiResponseFactory.Success("Đổi mật khẩu thành công. Vui lòng đăng nhập lại bằng mật khẩu mới."));
    }
}
