using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models;

/// <summary>
/// Số ngày phép còn lại của mỗi nhân viên theo từng loại nghỉ phép và từng năm.
/// </summary>
public class LeaveBalance
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required(ErrorMessage = "UserId là bắt buộc.")]
    public int UserId { get; set; }

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }

    [Required(ErrorMessage = "LeaveTypeId là bắt buộc.")]
    public int LeaveTypeId { get; set; }

    [ForeignKey(nameof(LeaveTypeId))]
    public LeaveType? LeaveType { get; set; }

    /// <summary>
    /// Năm áp dụng (ví dụ: 2026).
    /// </summary>
    [Required(ErrorMessage = "Năm không được để trống.")]
    [Range(2000, 2100, ErrorMessage = "Năm phải từ 2000 đến 2100.")]
    public int Year { get; set; }

    /// <summary>
    /// Tổng số ngày phép được cấp trong năm.
    /// </summary>
    [Range(0, 365, ErrorMessage = "Tổng ngày phép phải từ 0 đến 365.")]
    [Column(TypeName = "decimal(5,1)")]
    public decimal TotalDays { get; set; }

    /// <summary>
    /// Số ngày phép đã sử dụng (đã duyệt).
    /// </summary>
    [Range(0, 365, ErrorMessage = "Số ngày đã dùng phải từ 0 đến 365.")]
    [Column(TypeName = "decimal(5,1)")]
    public decimal UsedDays { get; set; } = 0;

    /// <summary>
    /// Số ngày phép đang chờ duyệt (Pending).
    /// </summary>
    [Range(0, 365, ErrorMessage = "Số ngày chờ duyệt phải từ 0 đến 365.")]
    [Column(TypeName = "decimal(5,1)")]
    public decimal PendingDays { get; set; } = 0;

    /// <summary>
    /// Số ngày phép còn lại thực tế có thể đăng ký = Total - Used - Pending.
    /// </summary>
    [NotMapped]
    public decimal RemainingDays => TotalDays - UsedDays - PendingDays;

    /// <summary>
    /// Số ngày phép chuyển tiếp từ năm trước.
    /// </summary>
    [Range(0, 365, ErrorMessage = "Số ngày chuyển tiếp phải từ 0 đến 365.")]
    [Column(TypeName = "decimal(5,1)")]
    public decimal CarryOverDays { get; set; } = 0;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
