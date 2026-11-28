using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.Departments;

public class DepartmentDto
{
    [Required(ErrorMessage = "Tên phòng ban không được để trống.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên phòng ban phải từ 2 đến 100 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "Mã phòng ban không được vượt quá 20 ký tự.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "ManagerId phải lớn hơn 0.")]
    public int? ManagerId { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CreateDepartmentDto : DepartmentDto
{
}

public class UpdateDepartmentDto : DepartmentDto
{
}

public class DepartmentResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public bool IsActive { get; set; }
    public int TotalMembers { get; set; }
    public DateTime CreatedAt { get; set; }
}
