
namespace CityRelay.Domain.Enums;

/// <summary>
/// 车辆证件状态。
/// 对应 VehicleCertificates.CertificateStatus。
/// </summary>
public enum VehicleCertificateStatus : byte
{
    /// <summary>
    /// 未提交。
    /// </summary>
    NotSubmitted = 1,

    /// <summary>
    /// 待审核。
    /// </summary>
    Pending = 2,

    /// <summary>
    /// 审核通过。
    /// </summary>
    Approved = 3,

    /// <summary>
    /// 审核拒绝。
    /// </summary>
    Rejected = 4,

    /// <summary>
    /// 已过期。
    /// </summary>
    Expired = 5
}
