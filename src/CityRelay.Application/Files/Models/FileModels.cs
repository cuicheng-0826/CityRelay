using CityRelay.Domain.Enums;

namespace CityRelay.Application.Files.Models;

/// <summary>
/// 文件上传请求。
/// </summary>
public sealed class UploadFileRequest
{
    /// <summary>
    /// 客户端提交的原始文件名。
    /// </summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>
    /// 客户端声明的 MIME 类型，仅用于与实际内容比对，不作为可信依据。
    /// </summary>
    public string? DeclaredContentType { get; init; }

    /// <summary>
    /// 文件分类（仅 1—5 开放）。
    /// </summary>
    public FileCategory FileCategory { get; init; }

    /// <summary>
    /// 客户端声明的文件长度，仅用于展示，实际以读取到的内容长度为准。
    /// </summary>
    public long DeclaredLength { get; init; }

    /// <summary>
    /// 文件内容流。
    /// </summary>
    public Stream Content { get; init; } = Stream.Null;
}

/// <summary>
/// 文件元数据。
/// </summary>
public sealed class FileMetadataDto
{
    public long Id { get; init; }

    /// <summary>
    /// 文件业务编号。
    /// </summary>
    public string FileNo { get; init; } = string.Empty;

    /// <summary>
    /// 原始文件名。
    /// </summary>
    public string OriginalFileName { get; init; } = string.Empty;

    /// <summary>
    /// 文件扩展名（小写、带前导点）。
    /// </summary>
    public string? FileExtension { get; init; }

    /// <summary>
    /// 服务端识别的内容类型。
    /// </summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>
    /// 文件字节数。
    /// </summary>
    public long FileSize { get; init; }

    public FileCategory FileCategory { get; init; }

    public FileStatus FileStatus { get; init; }

    public long? UploadedByUserId { get; init; }

    public DateTime UploadedAt { get; init; }

    public DateTime? DeletedAt { get; init; }

    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// 文件查询请求。
/// </summary>
public sealed class FileQueryRequest
{
    /// <summary>
    /// 文件分类筛选。
    /// </summary>
    public FileCategory? FileCategory { get; init; }

    /// <summary>
    /// 文件状态筛选。
    /// </summary>
    public FileStatus? FileStatus { get; init; }

    /// <summary>
    /// 上传人筛选；仅平台后台管理员/审核员可用，普通用户忽略该条件。
    /// </summary>
    public long? UploadedByUserId { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}

/// <summary>
/// 文件分页查询结果。
/// </summary>
public sealed class FilePageDto
{
    public IReadOnlyList<FileMetadataDto> Items { get; init; }
        = Array.Empty<FileMetadataDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 文件内容读取结果。
/// 调用方负责释放 <see cref="Content"/>。
/// </summary>
public sealed class FileDownloadResult
{
    public Stream Content { get; init; } = Stream.Null;

    /// <summary>
    /// 服务端识别的内容类型。
    /// </summary>
    public string ContentType { get; init; } = string.Empty;

    /// <summary>
    /// 原始文件名，用于下载响应。
    /// </summary>
    public string OriginalFileName { get; init; } = string.Empty;

    public long FileSize { get; init; }
}
