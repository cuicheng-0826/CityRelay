namespace CityRelay.Domain.Enums;

/// <summary>
/// 文件业务分类。
/// 对应 FileRecords.FileCategory（R3.1 CHECK：IN (1,2,3,4,5,6,7,8,9)）。
/// </summary>
/// <remarks>
/// 基线仅收敛了 1—5 的业务语义，6—9 为 CHECK 允许但语义尚未收敛的预留取值，
/// 待项目负责人确认后命名。在确认前不得写入 6—9。
/// </remarks>
public enum FileCategory : byte
{
    /// <summary>
    /// 用户头像。
    /// </summary>
    UserAvatar = 1,

    /// <summary>
    /// 司机证件。
    /// </summary>
    DriverCertificate = 2,

    /// <summary>
    /// 车辆证件。
    /// </summary>
    VehicleCertificate = 3,

    /// <summary>
    /// 货源图片。
    /// </summary>
    FreightImage = 4,

    /// <summary>
    /// 货源其他资料。
    /// </summary>
    FreightAttachment = 5,

    /// <summary>
    /// 预留分类 6。业务语义待确认，确认前不得使用。
    /// </summary>
    Reserved6 = 6,

    /// <summary>
    /// 预留分类 7。业务语义待确认，确认前不得使用。
    /// </summary>
    Reserved7 = 7,

    /// <summary>
    /// 预留分类 8。业务语义待确认，确认前不得使用。
    /// </summary>
    Reserved8 = 8,

    /// <summary>
    /// 预留分类 9。业务语义待确认，确认前不得使用。
    /// </summary>
    Reserved9 = 9
}
