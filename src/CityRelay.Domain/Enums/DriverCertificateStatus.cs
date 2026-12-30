namespace CityRelay.Domain.Enums;

/// <summary>
/// 司机证件状态。
/// 对应 DriverCertificates.CertificateStatus（R3.1 CHECK：IN (1,2,3,4,5)）。
/// </summary>
public enum DriverCertificateStatus : byte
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
