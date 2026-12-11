using System.Text.RegularExpressions;
using San3ty.Application.Interfaces.Storage;

namespace San3ty.Infrastructure.Services;

public class LocalFileUploadService : IFileUploadService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp"
    };

    public (bool IsValid, string? ErrorMessage) ValidateImage(string originalFileName, string contentType, long length, Stream fileStream)
    {
        if (length <= 0)
        {
            return (false, "الملف المرفوع فارغ.");
        }

        if (length > MaxFileSizeBytes)
        {
            return (false, "حجم الصورة يتجاوز الحد الأقصى المسموح به (5 ميجابايت).");
        }

        var ext = Path.GetExtension(originalFileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
        {
            return (false, "صيغة الملف غير مدعومة. الصيغ المسموحة فقط: JPG, JPEG, PNG, WEBP.");
        }

        if (string.IsNullOrWhiteSpace(contentType) || !AllowedContentTypes.Contains(contentType))
        {
            return (false, "نوع الملف (Content-Type) غير مسموح به. يرجى رفع صورة صالحة.");
        }

        if (fileStream == null || !fileStream.CanRead)
        {
            return (false, "تعذر قراءة محتوى الصورة المرفوعة.");
        }

        var originalPosition = fileStream.CanSeek ? fileStream.Position : 0;
        var header = new byte[12];
        var bytesRead = fileStream.Read(header, 0, header.Length);
        if (fileStream.CanSeek)
        {
            fileStream.Position = originalPosition;
        }

        if (!HasValidImageSignature(ext, header, bytesRead))
        {
            return (false, "محتوى الملف لا يطابق صيغة صورة حقيقية (JPG / PNG / WEBP).");
        }

        return (true, null);
    }

    public async Task<(bool Success, string? RelativeUrl, string? ErrorMessage)> SaveImageAsync(
        Stream fileStream,
        string originalFileName,
        string contentType,
        long length,
        string webRootPath,
        string categoryFolder)
    {
        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            return (false, null, "مسار حفظ الملفات على الخادم غير مهيأ.");
        }

        var (isValid, validationError) = ValidateImage(originalFileName, contentType, length, fileStream);
        if (!isValid)
        {
            return (false, null, validationError);
        }

        var safeCategory = SanitizeFolderPath(categoryFolder);
        if (string.IsNullOrWhiteSpace(safeCategory))
        {
            return (false, null, "مسار التصنيف غير صالح.");
        }

        var uploadsRoot = Path.GetFullPath(Path.Combine(webRootPath, "uploads"));
        var targetDirectory = Path.GetFullPath(Path.Combine(uploadsRoot, safeCategory));
        if (!targetDirectory.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase))
        {
            return (false, null, "مسار الحفظ غير مسموح به.");
        }

        Directory.CreateDirectory(targetDirectory);

        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
        var safeFileName = $"{Guid.NewGuid():N}{ext}";
        var fullFilePath = Path.GetFullPath(Path.Combine(targetDirectory, safeFileName));
        if (!fullFilePath.StartsWith(targetDirectory, StringComparison.OrdinalIgnoreCase))
        {
            return (false, null, "اسم الملف غير صالح.");
        }

        if (fileStream.CanSeek)
        {
            fileStream.Position = 0;
        }

        await using (var destination = new FileStream(fullFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await fileStream.CopyToAsync(destination);
        }

        var relativeUrl = $"/uploads/{safeCategory.Replace('\\', '/')}/{safeFileName}";
        return (true, relativeUrl, null);
    }

    private static string SanitizeFolderPath(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return string.Empty;
        var segments = folder.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s != "." && s != "..")
            .Select(s => Regex.Replace(s, @"[^a-zA-Z0-9_-]", ""))
            .Where(s => !string.IsNullOrWhiteSpace(s));
        return string.Join(Path.DirectorySeparatorChar, segments);
    }

    private static bool HasValidImageSignature(string ext, byte[] header, int bytesRead)
    {
        if (ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
        {
            return bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            return bytesRead >= 8 &&
                   header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                   header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        }

        if (ext.Equals(".webp", StringComparison.OrdinalIgnoreCase))
        {
            return bytesRead >= 12 &&
                   header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 && // RIFF
                   header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50; // WEBP
        }

        return false;
    }
}
