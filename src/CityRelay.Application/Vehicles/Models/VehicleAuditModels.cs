
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Vehicles.Models;

/// <summary>
/// 车辆提交审核请求。
/// </summary>
public sealed class SubmitVehicleAuditRequest
{
    /// <summary>
    /// 提交前读取到的车辆 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 车辆审核处理请求。
/// </summary>
public sealed class ReviewVehicleRequest
{
    /// <summary>
    /// 审核前读取到的车辆 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>
    /// 审核意见。
    /// 审核拒绝时必填。
    /// </summary>
    public string? AuditRemark { get; init; }
}

/// <summary>
/// 车辆审核历史记录 DTO。
/// </summary>
public sealed class VehicleAuditRecordDto
{
    public long Id { get; init; }

    public string AuditRecordNo { get; init; } = string.Empty;

    public long VehicleId { get; init; }

    /// <summary>
    /// 1 提交、2 通过、3 拒绝、4 重新提交。
    /// </summary>
    public AuditActionType AuditAction { get; init; }

    public VehicleAuditStatus? PreviousAuditStatus { get; init; }

    public VehicleAuditStatus CurrentAuditStatus { get; init; }

    public string? AuditRemark { get; init; }

    public long? OperatorUserId { get; init; }

    /// <summary>
    /// 1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType OperatorType { get; init; }

    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// 车辆审核历史查询结果。
/// </summary>
public sealed class VehicleAuditHistoryDto
{
    public long VehicleId { get; init; }

    public IReadOnlyList<VehicleAuditRecordDto> Items { get; init; }
        = Array.Empty<VehicleAuditRecordDto>();
}

/// <summary>
/// 待审核车辆分页查询结果。
/// </summary>
public sealed class PendingVehicleAuditPageDto
{
    public IReadOnlyList<VehicleDto> Items { get; init; }
        = Array.Empty<VehicleDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 车辆资料人工审核开关状态。
/// </summary>
public sealed class VehicleAuditToggleStateDto
{
    /// <summary>
    /// 人工审核是否开启。
    /// false 表示自动审核通过（默认状态）。
    /// </summary>
    public bool ManualAuditEnabled { get; init; }
}

/// <summary>
/// 一键自动通过存量待审核车辆结果。
/// </summary>
public sealed class AutoApprovePendingVehiclesResultDto
{
    /// <summary>
    /// 本次自动通过的车辆数量。
    /// </summary>
    public int ApprovedCount { get; init; }
}
