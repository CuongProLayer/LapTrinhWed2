using System.ComponentModel.DataAnnotations;

namespace ApiDemo.DTOs.Notifications;

public class CreateNotificationDto
{
    [Required(ErrorMessage = "UserId là bắt buộc.")]
    [Range(1, int.MaxValue, ErrorMessage = "UserId phải lớn hơn 0.")]
    public int UserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "LeaveRequestId phải lớn hơn 0.")]
    public int? LeaveRequestId { get; set; }

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [StringLength(200, ErrorMessage = "Tiêu đề không được vượt quá 200 ký tự.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung không được để trống.")]
    [StringLength(1000, ErrorMessage = "Nội dung không được vượt quá 1000 ký tự.")]
    public string Message { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Loại thông báo không được vượt quá 50 ký tự.")]
    public string Type { get; set; } = "System";
}

public class NotificationDto : CreateNotificationDto
{
}

public class NotificationResponseDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int? LeaveRequestId { get; set; }
    public int? RelatedRequestId { get; set; }
    public string? RedirectUrl { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class MyNotificationsResponseDto
{
    public List<NotificationResponseDto> Items { get; set; } = new();
    public int UnreadCount { get; set; }
    public int TotalCount { get; set; }
}
