namespace CityRelay.Domain.Enums;

/// <summary>
/// 文件存储提供方。
/// 对应 FileRecords.StorageProvider（R3.1 CHECK：IN (1,2)）。
/// </summary>
public enum FileStorageProvider : byte
{
    /// <summary>
    /// 本地文件系统。
    /// </summary>
    LocalFileSystem = 1,

    /// <summary>
    /// 对象存储。
    /// </summary>
    ObjectStorage = 2
}
