using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models;

public class LeaveRequest
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required(ErrorMessage = "UserId là bắt buộc.")]
    [Range(1, int.MaxValue, ErrorMessage = "UserId phải lớn hơn 0.")]
    public int UserId { get; set; }

    public User? User { get; set; }

    [Required(ErrorMessage = "LeaveTypeId là bắt buộc.")]
    public int LeaveTypeId { get; set; }

    [ForeignKey(nameof(LeaveTypeId))]
    public LeaveType? LeaveType { get; set; }

    [Required(ErrorMessage = "Ngày bắt đầu không được để trống.")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Ngày kết thúc không được để trống.")]
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Buổi nghỉ: FullDay, Morning, Afternoon
    /// </summary>
    [StringLength(20)]
    public string Session { get; set; } = "FullDay";

    /// <summary>
    /// Tổng số ngày nghỉ thực tế tính theo ca làm việc (bỏ T7, CN, ngày lễ, hỗ trợ 0.5 ngày).
    /// </summary>
    [Column(TypeName = "decimal(5,1)")]
    public decimal TotalDays { get; set; } = 1.0m;

    [Range(1, 365, ErrorMessage = "Số ngày nghỉ phải từ 1 đến 365.")]
    public int NumberOfDays { get; set; } = 1;

    [Required(ErrorMessage = "Lý do nghỉ không được để trống.")]
    [StringLength(500, MinimumLength = 5, ErrorMessage = "Lý do nghỉ phải từ 5 đến 500 ký tự.")]
    public string Reason { get; set; } = string.Empty;

    [StringLength(500)]
    public string? AttachmentUrl { get; set; }

    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    [RegularExpression(@"^(Pending|Approved|Rejected|Cancelled)$", ErrorMessage = "Trạng thái không hợp lệ.")]
    public string Status { get; set; } = "Pending";

    public int? ApprovedBy { get; set; }

    public int? ReviewedById { get; set; }

    [ForeignKey(nameof(ReviewedById))]
    public User? ReviewedBy { get; set; }

    [StringLength(500)]
    public string? ReviewNote { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
