namespace CityRelay.Domain.Entities.Drivers;

/// <summary>
/// 司机证件及其历史版本。
/// 对应数据库表：DriverCertificates
/// </summary>
public class DriverCertificate
{
    public long Id { get; set; }

    /// <summary>
    /// 所属司机 ID。
    /// </summary>
    public long DriverId { get; set; }

    /// <summary>
    /// 证件类型编码。
    /// 具体编码以项目统一业务字典为准。
    /// </summary>
    public byte CertificateType { get; set; }

    /// <summary>
    /// 证件号码加密数据。
    /// 禁止存储证件号码明文。
    /// </summary>
    public byte[] CertificateNoCiphertext { get; set; } = null!;

    /// <summary>
    /// 证件号码 HMAC 摘要。
    /// 用于查重，不使用普通 SHA256。
    /// </summary>
    public byte[] CertificateNoHash { get; set; } = null!;

    /// <summary>
    /// 证件有效期开始日期。
    /// </summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>
    /// 证件有效期结束日期。
    /// 长期有效时可为空。
    /// </summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>
    /// 是否为当前版本。
    /// 同一司机同一证件类型最多一个当前版本。
    /// </summary>
    public bool IsCurrent { get; set; }

    /// <summary>
    /// 证件审核状态：
    /// 1 未提交
    /// 2 待审核
    /// 3 审核通过
    /// 4 审核拒绝
    /// </summary>
    public byte AuditStatus { get; set; } = 1;

    /// <summary>
    /// 提交审核时间（UTC）。
    /// </summary>
    public DateTime? SubmittedAt { get; set; }

    /// <summary>
    /// 审核完成时间（UTC）。
    /// </summary>
    public DateTime? AuditedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Driver Driver { get; set; } = null!;
}