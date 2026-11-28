using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.LeaveTypes;

public class LeaveTypeDto
{
    [Required(ErrorMessage = "Tên loại nghỉ phép không được để trống.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên loại nghỉ phép phải từ 2 đến 100 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
    public string Description { get; set; } = string.Empty;

    [Range(0, 365, ErrorMessage = "Số ngày mặc định phải từ 0 đến 365.")]
    public int DefaultDaysPerYear { get; set; } = 0;

    public bool IsCarryOverAllowed { get; set; } = false;

    public bool RequiresDocument { get; set; } = false;

    public bool IsActive { get; set; } = true;
}

public class CreateLeaveTypeDto : LeaveTypeDto
{
}

public class UpdateLeaveTypeDto : LeaveTypeDto
{
}

public class LeaveTypeResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DefaultDaysPerYear { get; set; }
    public bool IsCarryOverAllowed { get; set; }
    public bool RequiresDocument { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
