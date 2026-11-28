using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models
{
    /// <summary>
    /// Thông báo gửi đến nhân viên khi đơn nghỉ thay đổi trạng thái.
    /// </summary>
    public class Notification
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// Người nhận thông báo.
        /// </summary>
        [Required(ErrorMessage = "UserId là bắt buộc.")]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        /// <summary>
        /// Đơn nghỉ liên quan (có thể null nếu thông báo hệ thống).
        /// </summary>
        public int? LeaveRequestId { get; set; }

        [ForeignKey(nameof(LeaveRequestId))]
        public LeaveRequest? LeaveRequest { get; set; }

        /// <summary>
        /// ID của LeaveRequest liên quan (tương thích các chuẩn DTO mới).
        /// </summary>
        public int? RelatedRequestId { get; set; }

        /// <summary>
        /// Đường dẫn Frontend để bấm vào đi thẳng tới trang cần xử lý.
        /// </summary>
        [StringLength(255, ErrorMessage = "Đường dẫn không được vượt quá 255 ký tự.")]
        public string? RedirectUrl { get; set; }

        [Required(ErrorMessage = "Tiêu đề không được để trống.")]
        [StringLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nội dung thông báo không được để trống.")]
        [StringLength(1000, ErrorMessage = "Nội dung không được vượt quá 1000 ký tự.")]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Loại thông báo: LeaveApproved, LeaveRejected, LeavePending, LeaveCancelled, System
        /// </summary>
        [StringLength(50, ErrorMessage = "Loại thông báo không được vượt quá 50 ký tự.")]
        public string Type { get; set; } = "System";

        public bool IsRead { get; set; } = false;

        public DateTime? ReadAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
