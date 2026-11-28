using ApiDemo.DTOs.Common;
using ApiDemo.DTOs.Users;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APIdemo.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>Lấy danh sách người dùng có phân trang và bộ lọc.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserResponseDto>>> GetAll([FromQuery] UserQueryParameters queryParams)
    {
        var result = await _userService.GetAllAsync(queryParams);
        return Ok(result);
    }

    /// <summary>Lấy chi tiết người dùng theo Id.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _userService.GetByIdAsync(id);
        if (user is null)
            return NotFound(ApiResponseFactory.Failure($"Không tìm thấy người dùng có Id = {id}."));

        return Ok(ApiResponse<UserResponseDto>.SuccessResult(user));
    }

    /// <summary>Tạo người dùng mới (Chỉ Admin và HR có quyền).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] UserDto dto)
    {
        var user = await _userService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, ApiResponse<UserResponseDto>.SuccessResult(user, "Tạo tài khoản nhân sự thành công."));
    }

    /// <summary>Cập nhật thông tin người dùng (Chỉ Admin và HR có quyền).</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UserDto dto)
    {
        var user = await _userService.UpdateAsync(id, dto);
        if (user is null)
            return NotFound(ApiResponseFactory.Failure($"Không tìm thấy người dùng có Id = {id}."));

        return Ok(ApiResponse<UserResponseDto>.SuccessResult(user, "Cập nhật tài khoản nhân sự thành công."));
    }

    /// <summary>Xóa người dùng (Chỉ Admin có quyền).</summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _userService.DeleteAsync(id);
        if (!deleted)
            return NotFound(ApiResponseFactory.Failure($"Không tìm thấy người dùng có Id = {id}."));

        return Ok(ApiResponseFactory.Success("Xóa người dùng thành công."));
    }

    /// <summary>Admin/HR cấp lại mật khẩu cho nhân sự.</summary>
    [Authorize(Roles = "Admin,HR")]
    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] AdminResetPasswordDto dto)
    {
        var idClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? User.FindFirst("sub")?.Value;
        int.TryParse(idClaim, out var currentAdminId);

        await _userService.ResetPasswordAsync(id, dto, currentAdminId);
        return Ok(ApiResponseFactory.Success("Cấp lại mật khẩu thành công. Nhân sự cần đăng nhập lại với mật khẩu mới."));
    }
}
