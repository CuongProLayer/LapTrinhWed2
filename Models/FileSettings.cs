namespace ApiDemo.Models;

/// <summary>
/// Cấu hình cho việc tải file lên (sử dụng Options Pattern).
/// </summary>
public class FileSettings
{
    public const string SectionName = "FileSettings";

    /// <summary>
    /// Giới hạn dung lượng tối đa của file tính theo MB (mặc định: 3MB).
    /// </summary>
    public double MaxFileSizeMB { get; set; } = 3.0;

    /// <summary>
    /// Dung lượng tối đa của file/ảnh tính theo bytes (mặc định 3MB = 3 * 1024 * 1024 = 3,145,728 bytes).
    /// </summary>
    public long MaxImageSize { get; set; } = 3 * 1024 * 1024;

    private string[] _allowedExtensions = [
        ".jpg", ".png", ".jpeg", ".webp", ".gif",
        ".docx", ".doc", ".pdf", ".xlsx", ".xls", ".pptx", ".txt", ".zip", ".rar"
    ];

    /// <summary>
    /// Các định dạng mở rộng cho phép. Nếu chứa "*" thì cho phép mọi loại file.
    /// </summary>
    public string[] AllowedExtensions
    {
        get => _allowedExtensions;
        set => _allowedExtensions = value?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? [
            ".jpg", ".png", ".jpeg", ".webp", ".gif",
            ".docx", ".doc", ".pdf", ".xlsx", ".xls", ".pptx", ".txt", ".zip", ".rar"
        ];
    }

    /// <summary>
    /// Kích thước tối đa tính theo bytes.
    /// Ưu tiên MaxFileSizeMB nếu > 0, nếu không tính theo MaxImageSize.
    /// </summary>
    public long MaxImageSizeBytes
    {
        get
        {
            if (MaxFileSizeMB > 0)
            {
                return (long)(MaxFileSizeMB * 1024 * 1024);
            }
            return MaxImageSize <= 1024 ? MaxImageSize * 1024 * 1024 : MaxImageSize;
        }
    }
}
