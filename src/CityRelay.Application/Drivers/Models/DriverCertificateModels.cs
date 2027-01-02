using CityRelay.Domain.Enums;

namespace CityRelay.Application.Drivers.Models;

/// <summary>
/// 新增司机证件请求。
/// </summary>
public sealed class CreateDriverCertificateRequest
{
    /// <summary>
    /// 证件类型：1 身份证、2 驾驶证、3 从业资格证。
    /// </summary>
    public DriverCertificateType CertificateType { get; init; }

    /// <summary>
    /// 证件号码明文。
    /// 服务层负责加密和计算 HMAC，禁止明文入库。
    /// </summary>
    public string? CertificateNumber { get; init; }

    /// <summary>
    /// 正面证件照文件 ID。
    /// </summary>
    public long? FrontFileId { get; init; }

    /// <summary>
    /// 背面证件照文件 ID。
    /// </summary>
    public long? BackFileId { get; init; }

    /// <summary>
    /// 签发日期。
    /// </summary>
    public DateOnly? IssueDate { get; init; }

    /// <summary>
    /// 到期日期。
    /// </summary>
    public DateOnly? ExpiryDate { get; init; }
}

/// <summary>
/// 修改司机证件请求。
/// 仅允许修改尚未提交审核或审核拒绝的当前版本证件。
/// </summary>
public sealed class UpdateDriverCertificateRequest
{
    /// <summary>
    /// 证件号码明文。
    /// </summary>
    public string? CertificateNumber { get; init; }

    public long? FrontFileId { get; init; }

    public long? BackFileId { get; init; }

    public DateOnly? IssueDate { get; init; }

    public DateOnly? ExpiryDate { get; init; }

    /// <summary>
    /// 修改前读取到的证件 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 司机证件审核请求。
/// </summary>
public sealed class ReviewDriverCertificateRequest
{
    /// <summary>
    /// 审核前读取到的证件 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>
    /// 审核意见。
    /// 审核拒绝时必填。
    /// </summary>
    public string? AuditRemark { get; init; }
}

/// <summary>
/// 司机证件详情。
/// 仅返回脱敏后的证件号码，不返回明文、密文或 HMAC 原始数据。
/// </summary>
public sealed class DriverCertificateDto
{
    public long Id { get; init; }

    /// <summary>
    /// 证件业务编号。
    /// </summary>
    public string CertificateNo { get; init; } = string.Empty;

    public long DriverId { get; init; }

    /// <summary>
    /// 1 身份证、2 驾驶证、3 从业资格证。
    /// </summary>
    public DriverCertificateType CertificateType { get; init; }

    /// <summary>
    /// 是否已设置证件号码。
    /// </summary>
    public bool HasCertificateNumber { get; init; }

    /// <summary>
    /// 脱敏后的证件号码（如 110101********1234）；未设置时为 null。
    /// 仅用于展示，不得作为再次提交的输入值。
    /// </summary>
    public string? MaskedCertificateNumber { get; init; }

    public long? FrontFileId { get; init; }

    public long? BackFileId { get; init; }

    public DateOnly? IssueDate { get; init; }

    public DateOnly? ExpiryDate { get; init; }

    /// <summary>
    /// 是否为当前版本。
    /// </summary>
    public bool IsCurrent { get; init; }

    /// <summary>
    /// 1 未提交、2 待审核、3 通过、4 拒绝、5 已过期。
    /// </summary>
    public DriverCertificateStatus CertificateStatus { get; init; }

    public long? AuditedByUserId { get; init; }

    public DateTime? AuditedAt { get; init; }

    public string? AuditRemark { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 司机证件版本列表。
/// 包含当前版本和历史版本。
/// </summary>
public sealed class DriverCertificateListDto
{
    public long DriverId { get; init; }

    public IReadOnlyList<DriverCertificateDto> Items { get; init; }
        = Array.Empty<DriverCertificateDto>();
}

/// <summary>
/// 司机证件人工审核开关状态。
/// </summary>
public sealed class DriverCertificateToggleStateDto
{
    /// <summary>
    /// 人工审核是否开启。
    /// false 表示自动审核通过（默认状态）。
    /// </summary>
    public bool ManualAuditEnabled { get; init; }

    /// <summary>
    /// 当前版本且处于待审核状态的证件数量。
    /// </summary>
    public int PendingCount { get; init; }
}

/// <summary>
/// 一键自动通过存量待审核司机证件结果。
/// </summary>
public sealed class AutoApprovePendingCertificatesResultDto
{
    /// <summary>
    /// 本次自动通过的证件数量。
    /// </summary>
    public int ApprovedCount { get; init; }
}
