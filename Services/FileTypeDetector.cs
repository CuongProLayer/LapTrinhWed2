namespace ApiDemo.Services;

public class FileDetectionResult
{
    public string OriginalFileName { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public string MagicSignature { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public double FileSizeMB { get; set; }
    public bool IsImage { get; set; }
    public bool IsDocument { get; set; }
}

public static class FileTypeDetector
{
    public static FileDetectionResult Detect(string fileName, byte[] bytes, string? clientMimeType = null)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var headerHex = GetHeaderHex(bytes, 8);

        var result = new FileDetectionResult
        {
            OriginalFileName = Path.GetFileName(fileName),
            Extension = ext,
            FileSizeBytes = bytes.Length,
            FileSizeMB = Math.Round(bytes.Length / 1024.0 / 1024.0, 2),
            MagicSignature = headerHex
        };

        // 1. Nhận diện qua Magic Bytes (File Signatures)
        if (StartsWithHex(bytes, "89-50-4E-47-0D-0A-1A-0A") || StartsWithHex(bytes, "89-50-4E-47"))
        {
            result.Category = "Hình ảnh (Image)";
            result.TypeName = "Ảnh PNG (.png)";
            result.MimeType = "image/png";
            result.IsImage = true;
            return result;
        }

        if (StartsWithHex(bytes, "FF-D8-FF"))
        {
            result.Category = "Hình ảnh (Image)";
            result.TypeName = "Ảnh JPEG/JPG (.jpg)";
            result.MimeType = "image/jpeg";
            result.IsImage = true;
            return result;
        }

        if (StartsWithHex(bytes, "47-49-46-38"))
        {
            result.Category = "Hình ảnh (Image)";
            result.TypeName = "Ảnh động GIF (.gif)";
            result.MimeType = "image/gif";
            result.IsImage = true;
            return result;
        }

        if (StartsWithHex(bytes, "25-50-44-46"))
        {
            result.Category = "Tài liệu (Document)";
            result.TypeName = "Tài liệu Adobe PDF (.pdf)";
            result.MimeType = "application/pdf";
            result.IsDocument = true;
            return result;
        }

        // Chữ ký PK.. (Zip Container - dùng cho Office OpenXML: docx, xlsx, pptx)
        if (StartsWithHex(bytes, "50-4B-03-04"))
        {
            if (ext == ".docx")
            {
                result.Category = "Tài liệu văn bản (Document)";
                result.TypeName = "Tài liệu Microsoft Word (.docx)";
                result.MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                result.IsDocument = true;
                return result;
            }
            if (ext == ".xlsx")
            {
                result.Category = "Bảng tính (Spreadsheet)";
                result.TypeName = "Bảng tính Microsoft Excel (.xlsx)";
                result.MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                result.IsDocument = true;
                return result;
            }
            if (ext == ".pptx")
            {
                result.Category = "Bản thuyết trình (Presentation)";
                result.TypeName = "Bản trình chiếu Microsoft PowerPoint (.pptx)";
                result.MimeType = "application/vnd.openxmlformats-officedocument.presentationml.presentation";
                result.IsDocument = true;
                return result;
            }

            result.Category = "Tệp nén (Archive)";
            result.TypeName = "Tệp nén định dạng ZIP (.zip)";
            result.MimeType = "application/zip";
            return result;
        }

        // Microsoft Compound Document (Office cũ 97-2003: .doc, .xls, .ppt)
        if (StartsWithHex(bytes, "D0-CF-11-E0-A1-B1-1A-E1"))
        {
            if (ext == ".doc")
            {
                result.Category = "Tài liệu văn bản (Document)";
                result.TypeName = "Tài liệu Microsoft Word 97-2003 (.doc)";
                result.MimeType = "application/msword";
                result.IsDocument = true;
                return result;
            }
            if (ext == ".xls")
            {
                result.Category = "Bảng tính (Spreadsheet)";
                result.TypeName = "Bảng tính Microsoft Excel 97-2003 (.xls)";
                result.MimeType = "application/vnd.ms-excel";
                result.IsDocument = true;
                return result;
            }
            if (ext == ".ppt")
            {
                result.Category = "Bản thuyết trình (Presentation)";
                result.TypeName = "Bản trình chiếu Microsoft PowerPoint 97-2003 (.ppt)";
                result.MimeType = "application/vnd.ms-powerpoint";
                result.IsDocument = true;
                return result;
            }
        }

        // 2. Nhận diện theo đuôi mở rộng và Client MIME Type (fallback)
        switch (ext)
        {
            case ".docx":
                result.Category = "Tài liệu văn bản (Document)";
                result.TypeName = "Tài liệu Microsoft Word (.docx)";
                result.MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                result.IsDocument = true;
                break;
            case ".doc":
                result.Category = "Tài liệu văn bản (Document)";
                result.TypeName = "Tài liệu Microsoft Word (.doc)";
                result.MimeType = "application/msword";
                result.IsDocument = true;
                break;
            case ".pdf":
                result.Category = "Tài liệu (Document)";
                result.TypeName = "Tài liệu Adobe PDF (.pdf)";
                result.MimeType = "application/pdf";
                result.IsDocument = true;
                break;
            case ".xlsx":
                result.Category = "Bảng tính (Spreadsheet)";
                result.TypeName = "Bảng tính Microsoft Excel (.xlsx)";
                result.MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                result.IsDocument = true;
                break;
            case ".xls":
                result.Category = "Bảng tính (Spreadsheet)";
                result.TypeName = "Bảng tính Microsoft Excel (.xls)";
                result.MimeType = "application/vnd.ms-excel";
                result.IsDocument = true;
                break;
            case ".pptx":
                result.Category = "Bản thuyết trình (Presentation)";
                result.TypeName = "Bản trình chiếu Microsoft PowerPoint (.pptx)";
                result.MimeType = "application/vnd.openxmlformats-officedocument.presentationml.presentation";
                result.IsDocument = true;
                break;
            case ".txt":
                result.Category = "Văn bản thuần (Plain Text)";
                result.TypeName = "Văn bản Text (.txt)";
                result.MimeType = "text/plain";
                result.IsDocument = true;
                break;
            case ".jpg":
            case ".jpeg":
                result.Category = "Hình ảnh (Image)";
                result.TypeName = "Ảnh JPEG/JPG (.jpg)";
                result.MimeType = "image/jpeg";
                result.IsImage = true;
                break;
            case ".png":
                result.Category = "Hình ảnh (Image)";
                result.TypeName = "Ảnh PNG (.png)";
                result.MimeType = "image/png";
                result.IsImage = true;
                break;
            case ".webp":
                result.Category = "Hình ảnh (Image)";
                result.TypeName = "Ảnh WebP (.webp)";
                result.MimeType = "image/webp";
                result.IsImage = true;
                break;
            case ".zip":
                result.Category = "Tệp nén (Archive)";
                result.TypeName = "Tệp nén ZIP (.zip)";
                result.MimeType = "application/zip";
                break;
            case ".rar":
                result.Category = "Tệp nén (Archive)";
                result.TypeName = "Tệp nén RAR (.rar)";
                result.MimeType = "application/x-rar-compressed";
                break;
            default:
                result.Category = "Tập tin khác (Other)";
                result.TypeName = string.IsNullOrEmpty(ext) ? "Không có định dạng mở rộng" : $"Định dạng {ext.ToUpper()}";
                result.MimeType = !string.IsNullOrWhiteSpace(clientMimeType) ? clientMimeType : "application/octet-stream";
                break;
        }

        return result;
    }

    private static string GetHeaderHex(byte[] bytes, int maxBytes)
    {
        if (bytes == null || bytes.Length == 0) return string.Empty;
        var count = Math.Min(bytes.Length, maxBytes);
        return BitConverter.ToString(bytes, 0, count);
    }

    private static bool StartsWithHex(byte[] bytes, string hexPattern)
    {
        var patternBytes = hexPattern.Split('-')
            .Select(h => Convert.ToByte(h, 16))
            .ToArray();

        if (bytes.Length < patternBytes.Length) return false;

        for (int i = 0; i < patternBytes.Length; i++)
        {
            if (bytes[i] != patternBytes[i]) return false;
        }

        return true;
    }
}

