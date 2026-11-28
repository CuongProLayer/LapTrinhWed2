namespace ApiDemo.DTOs.Common;

public class LeaveRequestQueryParameters : BaseQueryParameters
{
    public int? UserId { get; set; }
    public int? DepartmentId { get; set; }
    public string? Department { get; set; }
    public int? LeaveTypeId { get; set; }
    public string? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? Year { get; set; }
}
