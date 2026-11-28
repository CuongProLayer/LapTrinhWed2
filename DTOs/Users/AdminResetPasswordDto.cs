using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.Users;

public class AdminResetPasswordDto
{
    [Required(ErrorMessage = "Mật khẩu mới không được để trống.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu mới phải từ 8 đến 100 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;

    public bool MustChangePassword { get; set; } = true;
}
