using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.Holidays;

public class HolidayDto
{
    [Required(ErrorMessage = "Tên ngày nghỉ không được để trống.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Tên ngày nghỉ phải từ 2 đến 200 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ngày nghỉ không được để trống.")]
    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    [Range(2000, 2100, ErrorMessage = "Năm phải từ 2000 đến 2100.")]
    public int? Year { get; set; }

    [StringLength(50, ErrorMessage = "Loại không được vượt quá 50 ký tự.")]
    public string Type { get; set; } = "National";

    [StringLength(500, ErrorMessage = "Ghi chú không được vượt quá 500 ký tự.")]
    public string Note { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class CreateHolidayDto : HolidayDto
{
}

public class UpdateHolidayDto : HolidayDto
{
}

public class HolidayResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int? Year { get; set; }
    public string Type { get; set; } = "National";
    public string Note { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
