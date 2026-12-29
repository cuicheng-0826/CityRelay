using CityRelay.Domain.Entities.Users;

namespace CityRelay.Domain.Entities.Vehicles;

/// <summary>
/// 车辆证件及历史版本。
/// 对应数据库表：VehicleCertificates
/// </summary>
public class VehicleCertificate
{
    public long Id { get; set; }

    /// <summary>
    /// 证件业务编号。
    /// </summary>
    public string CertificateNo { get; set; } = null!;

    /// <summary>
    /// 所属车辆 ID。
    /// </summary>
    public long VehicleId { get; set; }

    /// <summary>
    /// 证件类型编码：1 机动车登记证书、2 行驶证、3 道路运输证、4 保险凭证。
    /// </summary>
    public byte CertificateType { get; set; }

    /// <summary>
    /// 证件号码加密数据。
    /// </summary>
    public byte[]? CertificateNumberCiphertext { get; set; }

    /// <summary>
    /// 证件号码 HMAC-SHA256 摘要。
    /// </summary>
    public byte[]? CertificateNumberHash { get; set; }

    /// <summary>
    /// 证件附件文件 ID。
    /// </summary>
    public long? FileId { get; set; }

    /// <summary>
    /// 签发日期。
    /// </summary>
    public DateOnly? IssueDate { get; set; }

    /// <summary>
    /// 到期日期。
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// 是否为当前版本。
    /// </summary>
    public bool IsCurrent { get; set; }

    /// <summary>
    /// 证件状态：1 未提交、2 待审核、3 通过、4 拒绝、5 过期。
    /// </summary>
    public byte CertificateStatus { get; set; } = 1;

    /// <summary>
    /// 审核人用户 ID。
    /// </summary>
    public long? AuditedByUserId { get; set; }

    /// <summary>
    /// 审核时间（UTC）。
    /// </summary>
    public DateTime? AuditedAt { get; set; }

    /// <summary>
    /// 审核意见。
    /// </summary>
    public string? AuditRemark { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Vehicle Vehicle { get; set; } = null!;

    public User? AuditedByUser { get; set; }
}
