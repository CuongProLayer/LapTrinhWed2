using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models
{
    /// <summary>
    /// Loại nghỉ phép: nghỉ năm, nghỉ bệnh, nghỉ thai sản, v.v.
    /// </summary>
    public class LeaveType
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên loại nghỉ phép không được để trống.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên loại nghỉ phép phải từ 2 đến 100 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Số ngày phép mặc định được cấp mỗi năm cho loại nghỉ này.
        /// </summary>
        [Range(0, 365, ErrorMessage = "Số ngày mặc định phải từ 0 đến 365.")]
        public int DefaultDaysPerYear { get; set; } = 0;

        /// <summary>
        /// Cho phép chuyển ngày phép còn dư sang năm sau không.
        /// </summary>
        public bool IsCarryOverAllowed { get; set; } = false;

        /// <summary>
        /// Loại này có yêu cầu giấy tờ đính kèm không (ví dụ: giấy bác sĩ khi nghỉ bệnh).
        /// </summary>
        public bool RequiresDocument { get; set; } = false;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
        public ICollection<LeaveBalance> LeaveBalances { get; set; } = new List<LeaveBalance>();
    }
}
