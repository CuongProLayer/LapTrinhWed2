namespace ApiDemo.DTOs.Reports;

public class DashboardReportDto
{
    public int TotalEmployees { get; set; }
    public int PendingRequestsCount { get; set; }
    public int ApprovedRequestsCount { get; set; }
    public int RejectedRequestsCount { get; set; }
    public int EmployeesOnLeaveTodayCount { get; set; }
    public List<MonthlyLeaveStatsDto> MonthlyStats { get; set; } = new();
    public List<DepartmentLeaveStatsDto> DepartmentStats { get; set; } = new();
}

public class MonthlyLeaveStatsDto
{
    public int Month { get; set; }
    public int TotalRequests { get; set; }
    public decimal TotalDays { get; set; }
}

public class DepartmentLeaveStatsDto
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalEmployees { get; set; }
    public int TotalRequests { get; set; }
    public decimal TotalDaysTaken { get; set; }
}
