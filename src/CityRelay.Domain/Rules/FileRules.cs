using System.Globalization;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 文件管理业务规则（DB13）。
/// 纯规则，不依赖数据库与文件系统。
/// </summary>
/// <remarks>
/// 已确认口径（2026-12-31）：
/// 1. FileCategory 仅 1—5 开放，6—9 为保留取值，上传时必须拒绝；
/// 2. 文件类型以文件内容魔数为准，客户端声明的 MIME 必须与实际内容一致。
/// </remarks>
public static class FileRules
{
    /// <summary>
    /// 原始文件名最大长度。
    /// </summary>
    public const int MaxOriginalFileNameLength = 255;

    /// <summary>
    /// 扩展名最大长度。
    /// </summary>
    public const int MaxExtensionLength = 20;

    /// <summary>
    /// 存储文件名最大长度。
    /// </summary>
    public const int MaxStoredFileNameLength = 255;

    /// <summary>
    /// JPEG 内容类型。
    /// </summary>
    public const string ContentTypeJpeg = "image/jpeg";

    /// <summary>
    /// PNG 内容类型。
    /// </summary>
    public const string ContentTypePng = "image/png";

    /// <summary>
    /// WebP 内容类型。
    /// </summary>
    public const string ContentTypeWebp = "image/webp";

    /// <summary>
    /// PDF 内容类型。
    /// </summary>
    public const string ContentTypePdf = "application/pdf";

    private static readonly Dictionary<string, string[]> ExtensionsByContentType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [ContentTypeJpeg] = [".jpg", ".jpeg"],
            [ContentTypePng] = [".png"],
            [ContentTypeWebp] = [".webp"],
            [ContentTypePdf] = [".pdf"]
        };

    private static readonly Dictionary<FileCategory, string[]> AllowedContentTypesByCategory =
        new()
        {
            [FileCategory.UserAvatar] =
                [ContentTypeJpeg, ContentTypePng, ContentTypeWebp],
            [FileCategory.DriverCertificate] =
                [ContentTypeJpeg, ContentTypePng, ContentTypePdf],
            [FileCategory.VehicleCertificate] =
                [ContentTypeJpeg, ContentTypePng, ContentTypePdf],
            [FileCategory.FreightImage] =
                [ContentTypeJpeg, ContentTypePng, ContentTypeWebp],
            [FileCategory.FreightAttachment] =
                [ContentTypeJpeg, ContentTypePng, ContentTypeWebp, ContentTypePdf]
        };

    /// <summary>
    /// 判断文件分类是否为已开放分类（1—5）。
    /// </summary>
    public static bool IsOpenCategory(FileCategory category)
    {
        return AllowedContentTypesByCategory.ContainsKey(category);
    }

    /// <summary>
    /// 校验文件分类是否已开放；保留分类 6—9 或未定义取值一律拒绝。
    /// </summary>
    public static void EnsureOpenCategory(FileCategory category)
    {
        if (!IsOpenCategory(category))
        {
            throw new ArgumentException("文件分类不受支持或未开放。", nameof(category));
        }
    }

    /// <summary>
    /// 判断指定内容类型是否允许用于该分类。
    /// </summary>
    public static bool IsContentTypeAllowed(
        FileCategory category,
        string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        if (!AllowedContentTypesByCategory.TryGetValue(category, out var allowed))
        {
            return false;
        }

        return allowed.Contains(contentType, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 按文件头魔数识别实际内容类型；无法识别返回 null。
    /// </summary>
    public static string? DetectContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 &&
            content[0] == 0xFF &&
            content[1] == 0xD8 &&
            content[2] == 0xFF)
        {
            return ContentTypeJpeg;
        }

        if (content.Length >= 8 &&
            content[0] == 0x89 &&
            content[1] == 0x50 &&
            content[2] == 0x4E &&
            content[3] == 0x47 &&
            content[4] == 0x0D &&
            content[5] == 0x0A &&
            content[6] == 0x1A &&
            content[7] == 0x0A)
        {
            return ContentTypePng;
        }

        if (content.Length >= 12 &&
            content[0] == (byte)'R' &&
            content[1] == (byte)'I' &&
            content[2] == (byte)'F' &&
            content[3] == (byte)'F' &&
            content[8] == (byte)'W' &&
            content[9] == (byte)'E' &&
            content[10] == (byte)'B' &&
            content[11] == (byte)'P')
        {
            return ContentTypeWebp;
        }

        if (content.Length >= 5 &&
            content[0] == (byte)'%' &&
            content[1] == (byte)'P' &&
            content[2] == (byte)'D' &&
            content[3] == (byte)'F' &&
            content[4] == (byte)'-')
        {
            return ContentTypePdf;
        }

        return null;
    }

    /// <summary>
    /// 规范化客户端声明的 MIME：去掉参数部分并转为小写。
    /// </summary>
    public static string? NormalizeDeclaredContentType(string? declaredContentType)
    {
        if (string.IsNullOrWhiteSpace(declaredContentType))
        {
            return null;
        }

        var value = declaredContentType.Trim();
        var parameterIndex = value.IndexOf(';');

        if (parameterIndex >= 0)
        {
            value = value[..parameterIndex].Trim();
        }

        return value.Length == 0
            ? null
            : value.ToLowerInvariant();
    }

    /// <summary>
    /// 校验客户端声明的 MIME 与实际检测结果一致。
    /// </summary>
    public static void EnsureDeclaredContentTypeMatches(
        string? declaredContentType,
        string detectedContentType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(detectedContentType);

        var normalized = NormalizeDeclaredContentType(declaredContentType);

        if (normalized is null)
        {
            throw new ArgumentException("缺少文件内容类型声明。");
        }

        if (!string.Equals(
                normalized,
                detectedContentType,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("客户端声明的文件类型与实际内容不符。");
        }
    }

    /// <summary>
    /// 规范并校验原始文件名，仅保留文件名本身，去除客户端路径部分。
    /// </summary>
    public static string NormalizeOriginalFileName(string? originalFileName)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            throw new ArgumentException("原始文件名不能为空。");
        }

        var normalized = originalFileName.Trim().Replace('\\', '/');
        var lastSeparator = normalized.LastIndexOf('/');

        if (lastSeparator >= 0)
        {
            normalized = normalized[(lastSeparator + 1)..].Trim();
        }

        if (normalized.Length == 0 ||
            normalized is "." or "..")
        {
            throw new ArgumentException("原始文件名无效。");
        }

        if (normalized.Length > MaxOriginalFileNameLength)
        {
            throw new ArgumentException(
                $"原始文件名长度不能超过 {MaxOriginalFileNameLength} 个字符。");
        }

        foreach (var ch in normalized)
        {
            if (char.IsControl(ch))
            {
                throw new ArgumentException("原始文件名包含非法控制字符。");
            }
        }

        return normalized;
    }

    /// <summary>
    /// 从原始文件名中提取规范化扩展名（小写、带前导点，例如 .jpg）。
    /// </summary>
    public static string NormalizeExtension(string originalFileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalFileName);

        var extension = Path.GetExtension(originalFileName)
            .Trim()
            .ToLowerInvariant();

        if (extension.Length == 0)
        {
            throw new ArgumentException("文件扩展名不能为空。");
        }

        if (extension.Length > MaxExtensionLength)
        {
            throw new ArgumentException(
                $"文件扩展名长度不能超过 {MaxExtensionLength} 个字符。");
        }

        return extension;
    }

    /// <summary>
    /// 校验扩展名与实际内容类型匹配。
    /// </summary>
    public static void EnsureExtensionMatchesContentType(
        string extension,
        string contentType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        if (!ExtensionsByContentType.TryGetValue(contentType, out var extensions) ||
            !extensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("文件扩展名与实际内容类型不符。");
        }
    }

    /// <summary>
    /// 校验文件大小在允许范围内。
    /// </summary>
    public static void EnsureFileSize(long fileSize, long maxSizeBytes)
    {
        if (maxSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxSizeBytes),
                "文件大小上限必须大于零。");
        }

        if (fileSize <= 0)
        {
            throw new ArgumentException("文件内容不能为空。");
        }

        if (fileSize > maxSizeBytes)
        {
            throw new ArgumentException(
                $"文件大小不能超过 {maxSizeBytes} 字节。");
        }
    }

    /// <summary>
    /// 生成存储文件名：文件业务编号 + 扩展名。
    /// </summary>
    public static string GetStoredFileName(
        string fileNo,
        string extension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileNo);
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);

        var storedFileName = fileNo + extension;

        if (storedFileName.Length > MaxStoredFileNameLength)
        {
            throw new InvalidOperationException("生成的存储文件名超过长度限制。");
        }

        return storedFileName;
    }

    /// <summary>
    /// 获取分类对应的存储目录名。
    /// </summary>
    public static string GetCategoryFolder(FileCategory category)
    {
        return category switch
        {
            FileCategory.UserAvatar => "avatars",
            FileCategory.DriverCertificate => "driver-certificates",
            FileCategory.VehicleCertificate => "vehicle-certificates",
            FileCategory.FreightImage => "freight-images",
            FileCategory.FreightAttachment => "freight-attachments",
            _ => throw new ArgumentException("文件分类不受支持或未开放。", nameof(category))
        };
    }

    /// <summary>
    /// 生成容器内相对存储路径。路径由服务端生成，不信任客户端输入。
    /// </summary>
    public static string BuildStoragePath(
        FileCategory category,
        DateTime utcNow,
        string storedFileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storedFileName);

        var folder = GetCategoryFolder(category);
        var year = utcNow.ToString("yyyy", CultureInfo.InvariantCulture);
        var month = utcNow.ToString("MM", CultureInfo.InvariantCulture);

        return $"{folder}/{year}/{month}/{storedFileName}";
    }
}
