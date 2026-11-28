using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models
{
    /// <summary>
    /// Ngày lễ/ngày nghỉ quốc gia hoặc ngày nghỉ công ty.
    /// </summary>
    public class Holiday
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên ngày nghỉ không được để trống.")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Tên ngày nghỉ phải từ 2 đến 200 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ngày nghỉ không được để trống.")]
        public DateTime Date { get; set; }

        /// <summary>
        /// Nếu null thì áp dụng hàng năm vào ngày/tháng đó.
        /// Nếu có giá trị thì chỉ áp dụng đúng năm đó.
        /// </summary>
        public int? Year { get; set; }

        /// <summary>
        /// Loại ngày nghỉ: National (quốc gia), Company (công ty), Regional (địa phương)
        /// </summary>
        [StringLength(50, ErrorMessage = "Loại không được vượt quá 50 ký tự.")]
        public string Type { get; set; } = "National";

        [StringLength(500, ErrorMessage = "Ghi chú không được vượt quá 500 ký tự.")]
        public string Note { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
