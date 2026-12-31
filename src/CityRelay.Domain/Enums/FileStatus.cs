namespace CityRelay.Domain.Enums;

/// <summary>
/// 文件状态。
/// 对应 FileRecords.FileStatus（R3.1 CHECK：IN (1,2,3)）。
/// 基线约束：仅当 FileStatus = 2 时 DeletedAt 必须非空，其余取值 DeletedAt 必须为空。
/// </summary>
public enum FileStatus : byte
{
    /// <summary>
    /// 正常。文件可用，访问前仍需执行文件权限检查。
    /// </summary>
    Active = 1,

    /// <summary>
    /// 已删除。逻辑删除，必须同时记录 DeletedAt。
    /// </summary>
    Deleted = 2,

    /// <summary>
    /// 存储异常。元数据保留，但物理文件缺失或读取失败，不可再访问。
    /// </summary>
    StorageError = 3
}
