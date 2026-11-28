using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models;

public class User
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [StringLength(50, ErrorMessage = "Tên đăng nhập không được vượt quá 50 ký tự.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Họ tên phải từ 3 đến 50 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(100, ErrorMessage = "Email không được vượt quá 100 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu không được để trống.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 đến 100 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò không được để trống.")]
    [StringLength(20, ErrorMessage = "Vai trò không được vượt quá 20 ký tự.")]
    public string Role { get; set; } = "Employee";

    /// <summary>
    /// Tên phòng ban dạng text (giữ tương thích ngược). Dùng DepartmentId để liên kết với bảng Department.
    /// </summary>
    [StringLength(50, ErrorMessage = "Phòng ban không được vượt quá 50 ký tự.")]
    public string Department { get; set; } = string.Empty;

    /// <summary>
    /// FK đến bảng Department (tuỳ chọn).
    /// </summary>
    public int? DepartmentId { get; set; }

    [ForeignKey(nameof(DepartmentId))]
    public Department? DepartmentNav { get; set; }

    [Range(0, 365, ErrorMessage = "Số ngày phép phải nằm trong khoảng 0 đến 365.")]
    public int LeaveDays { get; set; } = 12;

    public bool MustChangePassword { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public DateTime? DeletedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();

    public ICollection<LeaveBalance> LeaveBalances { get; set; } = new List<LeaveBalance>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
