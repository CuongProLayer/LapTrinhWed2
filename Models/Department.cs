using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApiDemo.Models
{
    /// <summary>
    /// Phòng ban của công ty.
    /// </summary>
    public class Department
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên phòng ban không được để trống.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên phòng ban phải từ 2 đến 100 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Mã phòng ban không được vượt quá 20 ký tự.")]
        public string Code { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự.")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Trưởng phòng / người quản lý phòng ban (FK tới User).
        /// </summary>
        public int? ManagerId { get; set; }

        [ForeignKey(nameof(ManagerId))]
        public User? Manager { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? DeletedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
