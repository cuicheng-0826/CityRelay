using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Drivers;

/// <summary>
/// 司机证件及其历史版本。
/// 对应数据库表：DriverCertificates
/// </summary>
public class DriverCertificate
{
    public long Id { get; set; }

    /// <summary>
    /// 证件业务编号。
    /// </summary>
    public string CertificateNo { get; set; } = null!;

    /// <summary>
    /// 所属司机 ID。
    /// </summary>
    public long DriverId { get; set; }

    /// <summary>
    /// 证件类型编码：1 身份证、2 驾驶证、3 从业资格证。
    /// </summary>
    public DriverCertificateType CertificateType { get; set; }

    /// <summary>
    /// 证件号码加密数据。
    /// </summary>
    public byte[]? CertificateNumberCiphertext { get; set; }

    /// <summary>
    /// 证件号码 HMAC 摘要。
    /// </summary>
    public byte[]? CertificateNumberHash { get; set; }

    /// <summary>
    /// 正面证件照文件 ID。
    /// </summary>
    public long? FrontFileId { get; set; }

    /// <summary>
    /// 背面证件照文件 ID。
    /// </summary>
    public long? BackFileId { get; set; }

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
    public DriverCertificateStatus CertificateStatus { get; set; } = DriverCertificateStatus.NotSubmitted;

    /// <summary>
    /// 审核人用户 ID。
    /// </summary>
    public long? AuditedByUserId { get; set; }

    /// <summary>
    /// 审核完成时间（UTC）。
    /// </summary>
    public DateTime? AuditedAt { get; set; }

    /// <summary>
    /// 审核意见。
    /// </summary>
    public string? AuditRemark { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Driver Driver { get; set; } = null!;

    public User? AuditedByUser { get; set; }
}
