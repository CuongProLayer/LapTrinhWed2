using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;

namespace ApiDemo.Services;

public class UploadedFileRecord
{
    public string OriginalFileName { get; set; } = string.Empty;
    public string SavedFileName { get; set; } = string.Empty;
    public string ContentHash { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.Now;
}

public interface IFileUploadTracker
{
    /// <summary>
    /// Kiểm tra xem file đã từng được upload trước đó hay chưa (dựa theo tên file gốc hoặc mã băm nội dung SHA256).
    /// </summary>
    bool IsFileAlreadyUploaded(string fileName, byte[] fileBytes, out string reason);

    /// <summary>
    /// Ghi nhận file đã upload thành công.
    /// </summary>
    void RecordUploadedFile(string fileName, byte[] fileBytes, string savedFileName);

    /// <summary>
    /// Lấy danh sách lịch sử các file đã upload.
    /// </summary>
    IReadOnlyList<UploadedFileRecord> GetHistory();

    /// <summary>
    /// Xóa lịch sử để phục vụ việc kiểm thử lại từ đầu.
    /// </summary>
    void ClearHistory();
}

public class FileUploadTracker : IFileUploadTracker
{
    private readonly ConcurrentDictionary<string, UploadedFileRecord> _filesByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, UploadedFileRecord> _filesByHash = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _historyFilePath;
    private readonly object _fileLock = new();

    public FileUploadTracker(IWebHostEnvironment environment)
    {
        var webRoot = environment.WebRootPath;
        if (string.IsNullOrEmpty(webRoot))
        {
            webRoot = Path.Combine(environment.ContentRootPath, "wwwroot");
        }
        var imagesDir = Path.Combine(webRoot, "images");
        if (!Directory.Exists(imagesDir))
        {
            Directory.CreateDirectory(imagesDir);
        }
        _historyFilePath = Path.Combine(imagesDir, ".upload_history.json");

        LoadHistoryFromDisk();
    }

    private void LoadHistoryFromDisk()
    {
        try
        {
            if (File.Exists(_historyFilePath))
            {
                var json = File.ReadAllText(_historyFilePath);
                var records = JsonSerializer.Deserialize<List<UploadedFileRecord>>(json);
                if (records != null)
                {
                    foreach (var record in records)
                    {
                        _filesByName[record.OriginalFileName] = record;
                        if (!string.IsNullOrEmpty(record.ContentHash))
                        {
                            _filesByHash[record.ContentHash] = record;
                        }
                    }
                }
            }
        }
        catch
        {
            // Bỏ qua lỗi khi đọc file lịch sử lúc khởi động
        }
    }

    private void SaveHistoryToDisk()
    {
        try
        {
            lock (_fileLock)
            {
                var records = _filesByName.Values.ToList();
                var json = JsonSerializer.Serialize(records, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_historyFilePath, json);
            }
        }
        catch
        {
            // Bỏ qua lỗi ghi file nhật ký
        }
    }

    public static string ComputeSha256Hash(byte[] bytes)
    {
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToHexString(hashBytes);
    }

    public bool IsFileAlreadyUploaded(string fileName, byte[] fileBytes, out string reason)
    {
        var cleanFileName = Path.GetFileName(fileName);

        // 1. Kiểm tra theo tên file gốc
        if (_filesByName.TryGetValue(cleanFileName, out var existingByName))
        {
            reason = $"File '{cleanFileName}' đã được upload trước đó vào lúc {existingByName.UploadedAt:yyyy-MM-dd HH:mm:ss} (Tên lưu trữ: {existingByName.SavedFileName}). Không cho phép upload 1 file 2 lần.";
            return true;
        }

        // 2. Kiểm tra theo nội dung mã băm (SHA256) để chống trường hợp cùng 1 file nhưng đổi tên
        var hash = ComputeSha256Hash(fileBytes);
        if (_filesByHash.TryGetValue(hash, out var existingByHash))
        {
            reason = $"Nội dung file '{cleanFileName}' hoàn toàn trùng khớp với file '{existingByHash.OriginalFileName}' đã upload trước đó. Không cho phép upload 1 file 2 lần.";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    public void RecordUploadedFile(string fileName, byte[] fileBytes, string savedFileName)
    {
        var cleanFileName = Path.GetFileName(fileName);
        var hash = ComputeSha256Hash(fileBytes);

        var record = new UploadedFileRecord
        {
            OriginalFileName = cleanFileName,
            SavedFileName = savedFileName,
            ContentHash = hash,
            FileSize = fileBytes.Length,
            UploadedAt = DateTime.Now
        };

        _filesByName[cleanFileName] = record;
        _filesByHash[hash] = record;

        SaveHistoryToDisk();
    }

    public IReadOnlyList<UploadedFileRecord> GetHistory()
    {
        return _filesByName.Values.OrderByDescending(r => r.UploadedAt).ToList();
    }

    public void ClearHistory()
    {
        _filesByName.Clear();
        _filesByHash.Clear();
        lock (_fileLock)
        {
            if (File.Exists(_historyFilePath))
            {
                File.Delete(_historyFilePath);
            }
        }
    }
}

