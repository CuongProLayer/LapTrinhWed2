using ApiDemo.Exceptions;

namespace ApiDemo.Services;

public class FileService : IFileService
{
    private readonly IWebHostEnvironment _env;
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".pdf"];
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5MB

    public FileService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<string> UploadLeaveAttachmentAsync(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            throw new BadRequestException("Vui lòng chọn file minh chứng và kích thước file phải lớn hơn 0.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            var mb = file.Length / 1024.0 / 1024.0;
            throw new BadRequestException($"Kích thước file ({mb:0.##}MB) vượt quá giới hạn tối đa cho phép (5MB).");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            throw new BadRequestException($"Định dạng file '{ext}' không được hỗ trợ. Chỉ chấp nhận các định dạng: {string.Join(", ", AllowedExtensions)}.");
        }

        var uploadsFolder = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads", "leave-attachments");
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        var uniqueFileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return $"/uploads/leave-attachments/{uniqueFileName}";
    }
}
