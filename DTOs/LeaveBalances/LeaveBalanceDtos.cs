using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.LeaveBalances;

public class LeaveBalanceDto
{
    [Required(ErrorMessage = "UserId là bắt buộc.")]
    [Range(1, int.MaxValue, ErrorMessage = "UserId phải lớn hơn 0.")]
    public int UserId { get; set; }

    [Required(ErrorMessage = "LeaveTypeId là bắt buộc.")]
    [Range(1, int.MaxValue, ErrorMessage = "LeaveTypeId phải lớn hơn 0.")]
    public int LeaveTypeId { get; set; }

    [Required(ErrorMessage = "Năm không được để trống.")]
    [Range(2000, 2100, ErrorMessage = "Năm phải từ 2000 đến 2100.")]
    public int Year { get; set; }

    [Range(0, 365, ErrorMessage = "Tổng ngày phép phải từ 0 đến 365.")]
    public decimal TotalDays { get; set; }

    [Range(0, 365, ErrorMessage = "Số ngày chuyển tiếp phải từ 0 đến 365.")]
    public decimal CarryOverDays { get; set; } = 0;
}

public class CreateLeaveBalanceDto : LeaveBalanceDto
{
}

public class UpdateLeaveBalanceUsedDto
{
    [Range(0, 365, ErrorMessage = "Số ngày đã dùng phải từ 0 đến 365.")]
    public decimal UsedDays { get; set; }
}

public class LeaveBalanceResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public int LeaveTypeId { get; set; }
    public string? LeaveTypeName { get; set; }
    public int Year { get; set; }
    public decimal TotalDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }
    public decimal RemainingDays => TotalDays - UsedDays - PendingDays;
    public decimal CarryOverDays { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class InitializeYearDto
{
    [Required(ErrorMessage = "Năm khởi tạo không được để trống.")]
    [Range(2020, 2100, ErrorMessage = "Năm khởi tạo phải từ 2020 đến 2100.")]
    public int Year { get; set; }
}

public class YearInitializationResultDto
{
    public int Year { get; set; }
    public int TotalActiveUsers { get; set; }
    public int NewlyInitializedCount { get; set; }
    public int AlreadyExistedCount { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class UserLeaveBalanceSummaryDto
{
    public bool IsInitialized { get; set; }
    public int Year { get; set; }
    public int UserId { get; set; }
    public decimal TotalDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }
    public decimal RemainingDays => Math.Max(0m, TotalDays - UsedDays - PendingDays);
    public string? Message { get; set; }
}
