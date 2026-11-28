using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models
{
    /// <summary>
    /// Lịch sử thay đổi trạng thái của đơn nghỉ phép để phục vụ kiểm tra/audit.
    /// </summary>
    public class AuditLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        /// <summary>
        /// Tên bảng/đối tượng bị tác động (ví dụ: "LeaveRequest", "User").
        /// </summary>
        [Required(ErrorMessage = "EntityName là bắt buộc.")]
        [StringLength(100, ErrorMessage = "EntityName không được vượt quá 100 ký tự.")]
        public string EntityName { get; set; } = string.Empty;

        /// <summary>
        /// Id của bản ghi bị thay đổi.
        /// </summary>
        [Required(ErrorMessage = "EntityId là bắt buộc.")]
        public int EntityId { get; set; }

        /// <summary>
        /// Hành động: Created, Updated, Deleted, Approved, Rejected, Cancelled
        /// </summary>
        [Required(ErrorMessage = "Action là bắt buộc.")]
        [StringLength(50, ErrorMessage = "Action không được vượt quá 50 ký tự.")]
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// Giá trị cũ (JSON hoặc text).
        /// </summary>
        [StringLength(4000, ErrorMessage = "OldValue không được vượt quá 4000 ký tự.")]
        public string? OldValue { get; set; }

        /// <summary>
        /// Giá trị mới (JSON hoặc text).
        /// </summary>
        [StringLength(4000, ErrorMessage = "NewValue không được vượt quá 4000 ký tự.")]
        public string? NewValue { get; set; }

        /// <summary>
        /// Người thực hiện hành động.
        /// </summary>
        public int? PerformedByUserId { get; set; }

        [ForeignKey(nameof(PerformedByUserId))]
        public User? PerformedByUser { get; set; }

        [StringLength(200, ErrorMessage = "Ghi chú không được vượt quá 200 ký tự.")]
        public string? Note { get; set; }

        /// <summary>
        /// Địa chỉ IP của người thực hiện.
        /// </summary>
        [StringLength(50, ErrorMessage = "IpAddress không được vượt quá 50 ký tự.")]
        public string? IpAddress { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
