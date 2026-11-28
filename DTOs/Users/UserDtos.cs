using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.Users;

public class UserDto
{
    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Họ tên phải từ 3 đến 50 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự.")]
    public string Email { get; set; } = string.Empty;

    public string? Password { get; set; }

    [Required(ErrorMessage = "Vai trò không được để trống.")]
    [StringLength(20, ErrorMessage = "Vai trò không được vượt quá 20 ký tự.")]
    public string Role { get; set; } = "Employee";

    [StringLength(50, ErrorMessage = "Phòng ban không được vượt quá 50 ký tự.")]
    public string Department { get; set; } = string.Empty;

    public int? DepartmentId { get; set; }

    [Range(0, 365, ErrorMessage = "Số ngày phép phải từ 0 đến 365.")]
    public int LeaveDays { get; set; } = 12;

    public bool MustChangePassword { get; set; } = true;

    public bool IsActive { get; set; } = true;
}

public class CreateUserDto : UserDto
{
}

public class UpdateUserDto : UserDto
{
}

public class UserResponseDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public object? DepartmentNav { get; set; }
    public int LeaveDays { get; set; }
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = false;
    public DateTime CreatedAt { get; set; }
}
