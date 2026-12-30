
namespace CityRelay.Domain.Enums;

/// <summary>
/// 车辆证件类型。
/// 对应 VehicleCertificates.CertificateType。
/// </summary>
public enum VehicleCertificateType : byte
{
    /// <summary>
    /// 机动车登记证书。
    /// </summary>
    MotorVehicleRegistrationCertificate = 1,

    /// <summary>
    /// 行驶证。
    /// </summary>
    VehicleLicense = 2,

    /// <summary>
    /// 道路运输证。
    /// </summary>
    RoadTransportCertificate = 3,

    /// <summary>
    /// 保险凭证。
    /// </summary>
    InsuranceCertificate = 4
}
