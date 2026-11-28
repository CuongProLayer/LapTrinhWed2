namespace ApiDemo.DTOs.Common;

public class UserQueryParameters : BaseQueryParameters
{
    public string? Role { get; set; }
    public int? DepartmentId { get; set; }
    public bool? IsActive { get; set; }
}
