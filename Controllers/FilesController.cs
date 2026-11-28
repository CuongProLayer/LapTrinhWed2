using ApiDemo.Exceptions;
using ApiDemo.Models;
using ApiDemo.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace APIdemo.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
[RequestSizeLimit(100 * 1024 * 1024)] // 100MB cho phép nhận file lớn để Controller kiểm tra và báo lỗi
public class FilesController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;
    private readonly FileSettings _fileSettings;
    private readonly IFileUploadTracker _fileTracker;

    public FilesController(
        IWebHostEnvironment environment,
        IOptions<FileSettings> fileSettingsOptions,
        IFileUploadTracker fileTracker)
    {
        _environment = environment;
        _fileSettings = fileSettingsOptions.Value;
        _fileTracker = fileTracker;
    }

    /// <summary>
    /// API Nhận diện file (chỉ phân tích và nhận diện loại file, định dạng, MIME type, chữ ký số Magic Bytes mà không bắt buộc lưu).
    /// </summary>
    [HttpPost("identify")]
    [HttpPost("detect")]
    public async Task<IActionResult> IdentifyFile(IFormFile? file)
    {
        file ??= Request.HasFormContentType ? Request.Form.Files.FirstOrDefault() : null;

        if (file == null || file.Length == 0)
        {
            throw new BadRequestException("Vui lòng chọn file cần nhận diện và kích thước phải lớn hơn 0.");
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var fileBytes = ms.ToArray();

        var detectionResult = FileTypeDetector.Detect(file.FileName, fileBytes, file.ContentType);

        return Ok(new
        {
            success = true,
            message = "Nhận diện file thành công.",
            data = detectionResult
        });
    }

    /// <summary>
    /// API upload 1 file:
    /// - Nhận diện loại file (Ảnh, Word .docx, PDF, Excel, v.v.).
    /// - Bắt buộc chọn file và kích thước > 0.
    /// - Không cho phép upload ảnh hay file nặng hơn 3MB (hoặc cấu hình MaxFileSizeMB/MaxImageSize).
    /// - Không cho phép upload 1 file 2 lần (kiểm tra theo tên file gốc và mã băm SHA256).
    /// - Tự động lưu ảnh vào wwwroot/images và tài liệu vào wwwroot/documents với tên ngẫu nhiên chống ghi đè.
    /// </summary>
    [HttpPost("upload")]
    [HttpPost]
    public async Task<IActionResult> UploadFile(IFormFile? file, [FromQuery] double? maxMb = null)
    {
        // 1. Bắt buộc Client phải chọn file và kích thước > 0
        file ??= Request.HasFormContentType ? Request.Form.Files.FirstOrDefault() : null;

        if (file == null || file.Length == 0)
        {
            throw new BadRequestException("Vui lòng chọn file và kích thước file phải lớn hơn 0.");
        }

        // 2. Kiểm tra kích thước file: Upload ảnh hay file nặng hơn 3MB thì báo lỗi
        var maxAllowedMb = maxMb.HasValue && maxMb.Value > 0 ? maxMb.Value : _fileSettings.MaxFileSizeMB;
        var maxAllowedBytes = (long)(maxAllowedMb * 1024 * 1024);

        if (file.Length > maxAllowedBytes)
        {
            var actualMb = file.Length / 1024.0 / 1024.0;
            throw new BadRequestException($"Kích thước file ({actualMb:0.##}MB) vượt quá giới hạn cho phép ({maxAllowedMb:0.##}MB). Upload ảnh hay file nặng hơn {maxAllowedMb:0.##}MB bị lỗi.");
        }

        // Đọc nội dung file ra byte array
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();

        // 3. Nhận diện file (File Type Detection)
        var detected = FileTypeDetector.Detect(file.FileName, fileBytes, file.ContentType);

        // 4. Kiểm tra định dạng cho phép (hỗ trợ cả ảnh và các file tài liệu phổ biến như docx, pdf, xlsx,...)
        var allowedExtensions = _fileSettings.AllowedExtensions ?? [".jpg", ".png", ".docx", ".pdf"];
        var isAllowAll = allowedExtensions.Length == 0 || allowedExtensions.Contains("*");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!isAllowAll && (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension)))
        {
            throw new BadRequestException($"Định dạng file '{extension}' không hợp lệ. Chỉ cho phép các định dạng: {string.Join(", ", allowedExtensions)}.");
        }

        // 5. Kiểm tra chức năng: Upload 1 file 2 lần thì bị lỗi
        if (_fileTracker.IsFileAlreadyUploaded(file.FileName, fileBytes, out var duplicateReason))
        {
            throw new BadRequestException(duplicateReason);
        }

        // 6. Lưu file vào thư mục wwwroot (ảnh lưu vào /images, tài liệu lưu vào /documents)
        var webRoot = _environment.WebRootPath;
        if (string.IsNullOrEmpty(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        var subFolder = detected.IsImage ? "images" : "documents";
        var uploadsFolder = Path.Combine(webRoot, subFolder);
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        await System.IO.File.WriteAllBytesAsync(filePath, fileBytes);

        // Ghi nhận file đã upload để chống upload lại lần thứ 2
        _fileTracker.RecordUploadedFile(file.FileName, fileBytes, uniqueFileName);

        return Ok(new
        {
            success = true,
            message = "Upload và nhận diện file thành công.",
            fileName = uniqueFileName,
            originalFileName = file.FileName,
            fileSize = file.Length,
            fileSizeMB = detected.FileSizeMB,
            fileUrl = $"/{subFolder}/{uniqueFileName}",
            detectedInfo = detected
        });
    }

    /// <summary>
    /// API upload nhiều file cùng lúc kết hợp nhận diện file:
    /// - Nhận diện định dạng từng file.
    /// - Kiểm tra từng file: dung lượng > 0, không được nặng hơn 3MB, định dạng hợp lệ.
    /// - Kiểm tra trùng lặp: không cho phép upload trùng lặp trong đợt này hoặc với các file đã upload trước đó.
    /// </summary>
    [HttpPost("upload-multiple")]
    [HttpPost("multiple")]
    public async Task<IActionResult> UploadMultipleFiles(List<IFormFile>? files, [FromQuery] double? maxMb = null)
    {
        if (files == null || files.Count == 0)
        {
            if (Request.HasFormContentType && Request.Form.Files.Count > 0)
            {
                files = Request.Form.Files.ToList();
            }
        }

        if (files == null || files.Count == 0)
        {
            throw new BadRequestException("Vui lòng chọn ít nhất một file để upload và kích thước file phải lớn hơn 0.");
        }

        var allowedExtensions = _fileSettings.AllowedExtensions ?? [".jpg", ".png", ".docx", ".pdf"];
        var isAllowAll = allowedExtensions.Length == 0 || allowedExtensions.Contains("*");
        var maxAllowedMb = maxMb.HasValue && maxMb.Value > 0 ? maxMb.Value : _fileSettings.MaxFileSizeMB;
        var maxAllowedBytes = (long)(maxAllowedMb * 1024 * 1024);

        var validationErrors = new List<string>();
        var validFilesData = new List<(IFormFile file, byte[] bytes, string extension, FileDetectionResult detected)>();
        var batchNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var batchHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Kiểm tra validation, nhận diện và trùng lặp cho từng file
        for (int i = 0; i < files.Count; i++)
        {
            var file = files[i];
            if (file == null || file.Length == 0)
            {
                validationErrors.Add($"File thứ {i + 1} ({file?.FileName ?? "rỗng"}) không hợp lệ: kích thước phải lớn hơn 0.");
                continue;
            }

            // Kiểm tra kích thước file (> 3MB báo lỗi)
            if (file.Length > maxAllowedBytes)
            {
                var actualMb = file.Length / 1024.0 / 1024.0;
                validationErrors.Add($"File '{file.FileName}' ({actualMb:0.##}MB) vượt quá giới hạn ({maxAllowedMb:0.##}MB). Upload ảnh hay file nặng hơn {maxAllowedMb:0.##}MB bị lỗi.");
                continue;
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!isAllowAll && (string.IsNullOrEmpty(extension) || !allowedExtensions.Contains(extension)))
            {
                validationErrors.Add($"File '{file.FileName}' có định dạng không hợp lệ ({extension}). Chỉ chấp nhận: {string.Join(", ", allowedExtensions)}.");
                continue;
            }

            // Đọc byte để hash và kiểm tra trùng lặp
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var fileBytes = ms.ToArray();
            var hash = FileUploadTracker.ComputeSha256Hash(fileBytes);

            // Kiểm tra trùng lặp ngay trong chính danh sách gửi lên
            if (!batchNames.Add(file.FileName))
            {
                validationErrors.Add($"File '{file.FileName}' bị gửi trùng lặp trong cùng một lần upload.");
                continue;
            }
            if (!batchHashes.Add(hash))
            {
                validationErrors.Add($"Nội dung file '{file.FileName}' bị trùng lặp với file khác trong cùng một lần upload.");
                continue;
            }

            // Kiểm tra trùng lặp với lịch sử đã upload trước đó
            if (_fileTracker.IsFileAlreadyUploaded(file.FileName, fileBytes, out var duplicateReason))
            {
                validationErrors.Add(duplicateReason);
                continue;
            }

            var detected = FileTypeDetector.Detect(file.FileName, fileBytes, file.ContentType);
            validFilesData.Add((file, fileBytes, extension, detected));
        }

        if (validationErrors.Count > 0)
        {
            throw new BadRequestException($"Dữ liệu upload không hợp lệ: {string.Join(" | ", validationErrors)}");
        }

        // 2. Lưu các file hợp lệ vào wwwroot
        var webRoot = _environment.WebRootPath;
        if (string.IsNullOrEmpty(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
        }

        var uploadedFiles = new List<object>();
        foreach (var item in validFilesData)
        {
            var subFolder = item.detected.IsImage ? "images" : "documents";
            var uploadsFolder = Path.Combine(webRoot, subFolder);
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = $"{Guid.NewGuid():N}{item.extension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            await System.IO.File.WriteAllBytesAsync(filePath, item.bytes);
            _fileTracker.RecordUploadedFile(item.file.FileName, item.bytes, uniqueFileName);

            uploadedFiles.Add(new
            {
                fileName = uniqueFileName,
                originalFileName = item.file.FileName,
                fileSize = item.file.Length,
                fileSizeMB = item.detected.FileSizeMB,
                fileUrl = $"/{subFolder}/{uniqueFileName}",
                detectedInfo = item.detected
            });
        }

        return Ok(new
        {
            success = true,
            message = $"Đã upload và nhận diện thành công {uploadedFiles.Count} file.",
            totalFiles = uploadedFiles.Count,
            files = uploadedFiles
        });
    }

    /// <summary>
    /// API xem danh sách các file đã upload (phục vụ kiểm tra trùng lặp).
    /// </summary>
    [HttpGet("history")]
    public IActionResult GetUploadHistory()
    {
        var history = _fileTracker.GetHistory();
        return Ok(new
        {
            success = true,
            total = history.Count,
            data = history
        });
    }

    /// <summary>
    /// API xóa lịch sử upload (hữu ích cho việc test).
    /// </summary>
    [HttpDelete("history")]
    public IActionResult ClearUploadHistory()
    {
        _fileTracker.ClearHistory();
        return Ok(new
        {
            success = true,
            message = "Đã xóa toàn bộ lịch sử các file upload thành công."
        });
    }

    /// <summary>
    /// API đọc cấu hình Environment và trả về tên môi trường đang chạy.
    /// </summary>
    [HttpGet("environment")]
    [HttpGet("env")]
    public IActionResult GetEnvironment()
    {
        return Ok(new
        {
            environment = _environment.EnvironmentName,
            environmentName = _environment.EnvironmentName,
            isDevelopment = _environment.IsDevelopment(),
            isProduction = _environment.IsProduction(),
            isStaging = _environment.IsStaging()
        });
    }
}
