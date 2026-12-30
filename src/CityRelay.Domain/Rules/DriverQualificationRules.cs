using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 司机报价资格判定规则。
/// 纯业务规则，不依赖数据库。
/// </summary>
public static class DriverQualificationRules
{
    /// <summary>
    /// 一期司机资格必备证件类型。
    /// 从业资格证按适用要求提供，不作为一期必备项。
    /// </summary>
    public static IReadOnlyList<DriverCertificateType> RequiredCertificateTypes { get; }
        = new[]
        {
            DriverCertificateType.IdentityCard,
            DriverCertificateType.DrivingLicense
        };

    /// <summary>
    /// 判断证件在指定日期是否可用于资格判断。
    /// 只有审核通过且未过期的当前版本才算有效证件。
    /// </summary>
    /// <param name="status">证件审核状态。</param>
    /// <param name="expiryDate">到期日期，为空表示长期有效。</param>
    /// <param name="today">当前日期。</param>
    public static bool IsCertificateEffective(
        DriverCertificateStatus status,
        DateOnly? expiryDate,
        DateOnly today)
    {
        if (status != DriverCertificateStatus.Approved)
        {
            return false;
        }

        if (!expiryDate.HasValue)
        {
            return true;
        }

        return expiryDate.Value >= today;
    }

    /// <summary>
    /// 判断司机档案本身是否具备报价资格。
    /// 不含证件维度，证件维度由调用方单独判定。
    /// </summary>
    public static bool IsDriverProfileQualified(
        DriverStatus driverStatus,
        DriverAuditStatus auditStatus)
    {
        return driverStatus == DriverStatus.Normal
               && auditStatus == DriverAuditStatus.Approved;
    }
}
