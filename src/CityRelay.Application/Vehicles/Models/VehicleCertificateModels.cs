
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Vehicles.Models;

/// <summary>
/// 新增车辆证件请求。
/// </summary>
public sealed class CreateVehicleCertificateRequest
{
    /// <summary>
    /// 证件类型。
    /// </summary>
    public VehicleCertificateType CertificateType { get; init; }

    /// <summary>
    /// 证件号码明文。
    /// 服务层负责加密和计算 HMAC，禁止明文入库。
    /// </summary>
    public string? CertificateNumber { get; init; }

    /// <summary>
    /// 已上传文件的记录 ID。
    /// </summary>
    public long? FileId { get; init; }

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
/// 修改车辆证件请求。
/// 仅允许修改尚未提交审核或审核拒绝的证件。
/// </summary>
public sealed class UpdateVehicleCertificateRequest
{
    public string? CertificateNumber { get; init; }

    public long? FileId { get; init; }

    public DateOnly? IssueDate { get; init; }

    public DateOnly? ExpiryDate { get; init; }

    /// <summary>
    /// 修改前读取到的 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 车辆证件详情。
/// 不返回证件号码密文或 HMAC 原始数据。
/// </summary>
public sealed class VehicleCertificateDto
{
    public long Id { get; init; }

    public string CertificateNo { get; init; } = string.Empty;

    public long VehicleId { get; init; }

    public VehicleCertificateType CertificateType { get; init; }

    /// <summary>
    /// 是否已设置证件号码。
    /// </summary>
    public bool HasCertificateNumber { get; init; }

    public long? FileId { get; init; }

    public DateOnly? IssueDate { get; init; }

    public DateOnly? ExpiryDate { get; init; }

    public bool IsCurrent { get; init; }

    public VehicleCertificateStatus CertificateStatus { get; init; }

    public long? AuditedByUserId { get; init; }

    public DateTime? AuditedAt { get; init; }

    public string? AuditRemark { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 车辆证件列表。
/// 包含当前版本和历史版本。
/// </summary>
public sealed class VehicleCertificateListDto
{
    public long VehicleId { get; init; }

    public IReadOnlyList<VehicleCertificateDto> Items { get; init; }
        = Array.Empty<VehicleCertificateDto>();
}

/// <summary>
/// 车辆证件审核处理请求。
/// </summary>
public sealed class ReviewVehicleCertificateRequest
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
/// 待审核车辆证件列表项。
/// </summary>
public sealed class PendingVehicleCertificateAuditItemDto
{
    public long Id { get; init; }

    public string CertificateNo { get; init; } = string.Empty;

    public long VehicleId { get; init; }

    public string VehicleNo { get; init; } = string.Empty;

    public string PlateNumber { get; init; } = string.Empty;

    public long OwnerUserId { get; init; }

    public VehicleCertificateType CertificateType { get; init; }

    /// <summary>
    /// 是否已设置证件号码。
    /// </summary>
    public bool HasCertificateNumber { get; init; }

    public DateOnly? IssueDate { get; init; }

    public DateOnly? ExpiryDate { get; init; }

    public VehicleCertificateStatus CertificateStatus { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 待审核车辆证件分页查询结果。
/// </summary>
public sealed class PendingVehicleCertificateAuditPageDto
{
    public IReadOnlyList<PendingVehicleCertificateAuditItemDto> Items { get; init; }
        = Array.Empty<PendingVehicleCertificateAuditItemDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 车辆证件人工审核开关状态。
/// </summary>
public sealed class VehicleCertificateToggleStateDto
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
/// 一键自动通过存量待审核车辆证件结果。
/// </summary>
public sealed class AutoApprovePendingVehicleCertificatesResultDto
{
    /// <summary>
    /// 本次自动通过的证件数量。
    /// </summary>
    public int ApprovedCount { get; init; }
}
