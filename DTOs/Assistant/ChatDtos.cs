using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.Assistant;

public class ChatTurnDto
{
    public string Sender { get; set; } = "user"; // "user" | "assistant"
    public string Message { get; set; } = string.Empty;
}

public class ChatRequestDto
{
    [Required(ErrorMessage = "Câu hỏi không được để trống.")]
    [StringLength(500, ErrorMessage = "Câu hỏi không được vượt quá 500 ký tự.")]
    public string Message { get; set; } = string.Empty;

    public int? Year { get; set; }

    public List<ChatTurnDto>? History { get; set; } = new();
}

public class AssistantActionDto
{
    public string Label { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

public class ChatResponseDto
{
    public string Reply { get; set; } = string.Empty;
    public string Mode { get; set; } = "LOCAL_DB"; // "AI" | "LOCAL_DB"
    public List<string> SuggestedQuestions { get; set; } = new();
    public AssistantActionDto? ActionLink { get; set; }
    public AssistantLeaveDraftDto? DraftLeaveRequest { get; set; }
}

public class AssistantLeaveDraftDto
{
    public string StartDate { get; set; } = string.Empty; // yyyy-MM-dd
    public string EndDate { get; set; } = string.Empty;   // yyyy-MM-dd
    public string Session { get; set; } = "FullDay";      // FullDay / Morning / Afternoon
    public decimal RequestedDays { get; set; }
    public decimal RemainingDaysBefore { get; set; }
    public decimal RemainingDaysAfter { get; set; }
    public int MaxConcurrentCountInRange { get; set; }
    public string? SuggestedReason { get; set; }
    public bool CanSubmit { get; set; }
}

/// <summary>
/// Gói dữ liệu thật trích xuất từ Database theo đúng quyền hạn (RBAC) của người dùng hiện tại
/// </summary>
public class AssistantDataContext
{
    // Thông tin người dùng hiện tại
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public int TargetYear { get; set; }

    // Quỹ phép cá nhân trong năm
    public decimal AnnualTotalDays { get; set; } = 12m;
    public decimal AnnualUsedDays { get; set; }
    public decimal AnnualPendingDays { get; set; }
    public decimal AnnualRemainingDays { get; set; }
    public bool IsBalanceInitialized { get; set; } = true;

    // 5 đơn nghỉ gần nhất của cá nhân
    public List<AssistantLeaveRequestItem> RecentPersonalRequests { get; set; } = new();

    // Các ngày lễ sắp tới trong năm
    public List<AssistantHolidayItem> UpcomingHolidays { get; set; } = new();

    // Các ngày trong 30 ngày tới đã kín 3/3 người nghỉ
    public List<string> FullyBookedDatesNext30Days { get; set; } = new();

    // Quy định chung của công ty
    public string CompanyPolicy { get; set; } =
        "Quy định nghỉ phép: Mỗi nhân sự có tối đa 12 ngày nghỉ làm việc/năm cho tất cả các lý do. " +
        "Hệ thống tự động loại trừ Thứ 7, Chủ Nhật và các ngày nghỉ Lễ theo lịch nhà nước. " +
        "Tối đa 3 nhân sự được nghỉ trong cùng 1 ngày làm việc trên toàn công ty. " +
        "Lý do xin nghỉ là bắt buộc (tối thiểu 5 ký tự).";

    // Dữ liệu bổ sung cho Manager (thuộc DepartmentId)
    public int ManagerPendingRequestsCount { get; set; }
    public List<AssistantPendingItem> ManagerPendingRequests { get; set; } = new();
    public List<string> ManagerDepartmentOnLeaveToday { get; set; } = new();

    // Dữ liệu bổ sung cho Admin / HR (toàn công ty)
    public int TotalActiveEmployees { get; set; }
    public int CompanyPendingRequestsCount { get; set; }
    public List<AssistantPendingItem> CompanyRecentPendingRequests { get; set; } = new();
    public List<AssistantEmployeeOnLeaveItem> CompanyOnLeaveToday { get; set; } = new();
    public List<AssistantDepartmentLeaveStats> DepartmentLeaveStats { get; set; } = new();
}

public class AssistantLeaveRequestItem
{
    public int Id { get; set; }
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
    public string Session { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string? ReviewNote { get; set; }
}

public class AssistantHolidayItem
{
    public string Name { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public class AssistantPendingItem
{
    public int RequestId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string EndDate { get; set; } = string.Empty;
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class AssistantEmployeeOnLeaveItem
{
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
}

public class AssistantDepartmentLeaveStats
{
    public string DepartmentName { get; set; } = string.Empty;
    public decimal TotalDaysTaken { get; set; }
    public int TotalEmployees { get; set; }
}
