using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Infrastructure;

/// <summary>
/// 文件元数据记录。
/// 对应数据库表：FileRecords
/// </summary>
public class FileRecord
{
    public long Id { get; set; }

    public string FileNo { get; set; } = null!;

    public string OriginalFileName { get; set; } = null!;

    public string StoredFileName { get; set; } = null!;

    public FileStorageProvider StorageProvider { get; set; }

    public string StorageContainer { get; set; } = null!;

    public string StoragePath { get; set; } = null!;

    public string? FileExtension { get; set; }

    public string ContentType { get; set; } = null!;

    public long FileSize { get; set; }

    public byte[]? FileHash { get; set; }

    public FileCategory FileCategory { get; set; }

    public FileStatus FileStatus { get; set; } = FileStatus.Active;

    public long? UploadedByUserId { get; set; }

    public DateTime UploadedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public User? UploadedByUser { get; set; }
}
