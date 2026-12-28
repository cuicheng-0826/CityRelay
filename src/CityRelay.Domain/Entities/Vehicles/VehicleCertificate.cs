using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Vehicles;

/// <summary>
/// 车辆证件及历史版本。
/// 对应数据库表：VehicleCertificates
/// </summary>
public class VehicleCertificate
{
    public long Id { get; set; }

    /// <summary>
    /// 所属车辆 ID。
    /// </summary>
    public long VehicleId { get; set; }

    /// <summary>
    /// 证件类型编码。
    /// 具体编码应与 R3.1 数据库基线一致。
    /// </summary>
    public byte CertificateType { get; set; }

    /// <summary>
    /// 证件号码加密数据。
    /// </summary>
    public byte[] CertificateNoCiphertext { get; set; } = null!;

    /// <summary>
    /// 证件号码 HMAC-SHA256 摘要。
    /// </summary>
    public byte[] CertificateNoHash { get; set; } = null!;

    /// <summary>
    /// 证件有效期开始日期。
    /// </summary>
    public DateOnly? ValidFrom { get; set; }

    /// <summary>
    /// 证件有效期结束日期。
    /// 长期有效时为空。
    /// </summary>
    public DateOnly? ValidTo { get; set; }

    /// <summary>
    /// 是否为当前版本。
    /// 同一车辆、同一证件类型最多一个当前版本。
    /// </summary>
    public bool IsCurrent { get; set; }

    /// <summary>
    /// 审核状态：
    /// 1 未提交
    /// 2 待审核
    /// 3 审核通过
    /// 4 审核拒绝
    /// </summary>
    public VehicleAuditStatus AuditStatus { get; set; }
        = VehicleAuditStatus.NotSubmitted;

    public DateTime? SubmittedAt { get; set; }

    public DateTime? AuditedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public Vehicle Vehicle { get; set; } = null!;
}