using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;

namespace DayHocTrucTuyen.Areas.Courses.Controllers;

internal static class CourseUploadHelper
{
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".svg"
    };

    private static readonly HashSet<string> AllowedAttachmentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".txt", ".csv", ".zip", ".rar", ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly FileExtensionContentTypeProvider ContentTypeProvider = new();

    public static async Task<(bool Ok, string? VirtualPath, string? Error)> SaveCoverImageAsync(
        IFormFile file,
        int maxMb,
        IWebHostEnvironment env)
    {
        if (file.Length <= 0)
            return (false, null, "Tệp ảnh bìa trống.");

        var maxBytes = maxMb * 1024L * 1024L;
        if (file.Length > maxBytes)
            return (false, null, $"Kích thước ảnh vượt quá giới hạn gói tài khoản của bạn ({maxMb}MB).");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedImageExtensions.Contains(ext))
            return (false, null, "Định dạng ảnh bìa không hợp lệ (chỉ chấp nhận JPG, PNG, WEBP, GIF, SVG).");

        return await SaveToUploadsFolderAsync(file, "covers", env);
    }

    public static async Task<(bool Ok, string? VirtualPath, string? Error)> SaveAttachmentAsync(
        IFormFile file,
        string subFolder,
        int maxMb,
        IWebHostEnvironment env)
    {
        if (file.Length <= 0)
            return (false, null, "Tệp đính kèm trống.");

        var maxBytes = maxMb * 1024L * 1024L;
        if (file.Length > maxBytes)
            return (false, null, $"Dung lượng tệp vượt quá giới hạn gói tài khoản hiện tại ({maxMb}MB).");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedAttachmentExtensions.Contains(ext))
            return (false, null, "Định dạng tệp đính kèm không được phép tải lên.");

        return await SaveToUploadsFolderAsync(file, subFolder, env);
    }

    public static string ExtractDisplayFileName(string? virtualPath)
    {
        if (string.IsNullOrWhiteSpace(virtualPath))
            return string.Empty;

        var fileName = Path.GetFileName(virtualPath);
        // Nếu có tiền tố {32-hex-guid}_ thì tách lấy tên tệp gốc dễ đọc
        if (fileName.Length > 33 && fileName[32] == '_')
            return fileName[33..];

        return fileName;
    }

    public static (bool Ok, string? PhysicalPath, string ContentType, string DownloadName) ResolveSafeUploadFile(
        string? virtualPath,
        IWebHostEnvironment env)
    {
        if (string.IsNullOrWhiteSpace(virtualPath))
            return (false, null, "application/octet-stream", string.Empty);

        var webRoot = GetWebRootPath(env);
        var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
        var relative = virtualPath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
        var candidatePath = Path.GetFullPath(Path.Combine(webRoot, relative));

        if (!candidatePath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(candidatePath))
            return (false, null, "application/octet-stream", string.Empty);

        var downloadName = ExtractDisplayFileName(virtualPath);
        if (!ContentTypeProvider.TryGetContentType(downloadName, out var contentType))
            contentType = "application/octet-stream";

        return (true, candidatePath, contentType, downloadName);
    }

    private static async Task<(bool Ok, string? VirtualPath, string? Error)> SaveToUploadsFolderAsync(
        IFormFile file,
        string subFolder,
        IWebHostEnvironment env)
    {
        var webRoot = GetWebRootPath(env);
        var targetDir = Path.Combine(webRoot, "uploads", subFolder);
        Directory.CreateDirectory(targetDir);

        var rawName = Path.GetFileName(file.FileName);
        var sanitized = Regex.Replace(rawName, @"[^\p{L}\p{N}\.\-_ ]", "_").Trim();
        if (string.IsNullOrWhiteSpace(sanitized))
            sanitized = "attachment" + Path.GetExtension(rawName);
        if (sanitized.Length > 100)
            sanitized = sanitized[^100..];

        var storedName = $"{Guid.NewGuid():N}_{sanitized}";
        var physicalPath = Path.Combine(targetDir, storedName);

        await using (var stream = new FileStream(physicalPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var normalizedSub = subFolder.Replace('\\', '/').Trim('/');
        return (true, $"/uploads/{normalizedSub}/{storedName}", null);
    }

    private static string GetWebRootPath(IWebHostEnvironment env)
    {
        if (!string.IsNullOrWhiteSpace(env.WebRootPath))
            return env.WebRootPath;

        return Path.Combine(env.ContentRootPath, "wwwroot");
    }
}
