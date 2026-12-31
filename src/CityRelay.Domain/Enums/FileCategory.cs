namespace CityRelay.Domain.Enums;

/// <summary>
/// 文件业务分类。
/// 对应 FileRecords.FileCategory（R3.1 CHECK：IN (1,2,3,4,5,6,7,8,9)）。
/// </summary>
/// <remarks>
/// 已确认口径（2026-12-31）：1—5 为本期开放分类；
/// 6—9 仅为 CHECK 允许的保留取值，业务语义未开放，
/// 上传接口必须拒绝写入，不得作为业务分类使用。
/// 证件细分由 DriverCertificates/VehicleCertificates 的 CertificateType 表达。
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
    /// 预留分类 6。未开放，不得写入。
    /// </summary>
    Reserved6 = 6,

    /// <summary>
    /// 预留分类 7。未开放，不得写入。
    /// </summary>
    Reserved7 = 7,

    /// <summary>
    /// 预留分类 8。未开放，不得写入。
    /// </summary>
    Reserved8 = 8,

    /// <summary>
    /// 预留分类 9。未开放，不得写入。
    /// </summary>
    Reserved9 = 9
}
