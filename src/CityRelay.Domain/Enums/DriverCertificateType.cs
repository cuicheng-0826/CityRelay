namespace CityRelay.Domain.Enums;

/// <summary>
/// 司机证件类型。
/// 对应 DriverCertificates.CertificateType（R3.1 CHECK：IN (1,2,3)）。
/// </summary>
public enum DriverCertificateType : byte
{
    /// <summary>
    /// 身份证。
    /// </summary>
    IdentityCard = 1,

    /// <summary>
    /// 驾驶证。
    /// </summary>
    DrivingLicense = 2,

    /// <summary>
    /// 从业资格证。
    /// </summary>
    QualificationCertificate = 3
}
