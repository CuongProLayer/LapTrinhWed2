using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.LeaveRequests;

public class LeaveRequestDto : IValidatableObject
{
    public int UserId { get; set; } = 0;

    public int? LeaveTypeId { get; set; } = 1;

    [Required(ErrorMessage = "Ngày bắt đầu không được để trống.")]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Ngày kết thúc không được để trống.")]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Buổi nghỉ: FullDay, Morning, Afternoon
    /// </summary>
    public string Session { get; set; } = "FullDay";

    [Required(ErrorMessage = "Lý do xin nghỉ không được để trống.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Lý do xin nghỉ phải từ 5 đến 500 ký tự.")]
    public string Reason { get; set; } = string.Empty;

    public string? AttachmentUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate.Date < StartDate.Date)
        {
            yield return new ValidationResult(
                "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu.",
                new[] { nameof(EndDate) });
        }

        if (Session != "FullDay" && StartDate.Date != EndDate.Date)
        {
            yield return new ValidationResult(
                "Nghỉ nửa ngày (Sáng hoặc Chiều) chỉ được áp dụng trong 1 ngày duy nhất.",
                new[] { nameof(Session) });
        }
    }
}

public class CreateLeaveRequestDto : LeaveRequestDto
{
}

public class LeaveRequestStatusDto
{
    [RegularExpression(@"^(Approved|Rejected|Pending|Cancelled)$", ErrorMessage = "Trạng thái chỉ được là Approved, Rejected, Pending hoặc Cancelled.")]
    public string? Status { get; set; }

    public int? ApprovedBy { get; set; }

    public string? ReviewNote { get; set; }
}

public class UpdateLeaveRequestStatusDto : LeaveRequestStatusDto
{
}

public class CalculateLeaveDaysDto
{
    public int? LeaveTypeId { get; set; } = 1;

    public int? UserId { get; set; }

    [Required(ErrorMessage = "Ngày bắt đầu không được để trống.")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Ngày kết thúc không được để trống.")]
    public DateTime EndDate { get; set; }

    public string Session { get; set; } = "FullDay";
}

public class LeaveDaysCalculationResultDto
{
    public decimal TotalWorkingDays { get; set; }
    public decimal RequestedDays { get; set; }
    public decimal? AvailableDays { get; set; }
    public decimal? RemainingAfterRequest { get; set; }
    public decimal AnnualUsedAndPending { get; set; }
    public decimal AnnualRemainingDays { get; set; }
    public string? MaxAllowedEndDate { get; set; }
    public bool IsLimitedType { get; set; }
    public bool IsOutOfBalance { get; set; }
    public bool IsExceedingBalance { get; set; }
    public bool IsAnnualLimitExceeded { get; set; }
    public bool IsDailyQuotaExceeded { get; set; }
    public List<string> FullDates { get; set; } = new();
    public bool IsOverlapping { get; set; }
    public bool CanSubmit { get; set; }
    public string? ErrorMessage { get; set; }
    public string Message { get; set; } = string.Empty;
    public int WeekendDaysCount { get; set; }
    public int HolidayDaysCount { get; set; }
    public List<string> HolidaysEncountered { get; set; } = new();
    public string Session { get; set; } = "FullDay";
}

public class LeaveRequestResponseDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int UserId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public int LeaveTypeId { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Session { get; set; } = "FullDay";
    public decimal TotalDays { get; set; }
    public int NumberOfDays => (int)Math.Ceiling(TotalDays);
    public string Reason { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public string Status { get; set; } = "Pending";
    public int? ReviewedById { get; set; }
    public string? ReviewerName { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
