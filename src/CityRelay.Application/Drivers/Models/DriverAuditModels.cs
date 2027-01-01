using CityRelay.Domain.Enums;

namespace CityRelay.Application.Drivers.Models;

/// <summary>
/// 提交司机资料审核请求。
/// </summary>
public sealed class SubmitDriverAuditRequest
{
    /// <summary>
    /// 提交前读取到的司机 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 司机资料审核处理请求。
/// </summary>
public sealed class ReviewDriverRequest
{
    /// <summary>
    /// 审核前读取到的司机 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>
    /// 审核意见。
    /// 审核拒绝时必填。
    /// </summary>
    public string? AuditRemark { get; init; }
}

/// <summary>
/// 司机审核历史记录。
/// </summary>
public sealed class DriverAuditRecordDto
{
    public long Id { get; init; }

    /// <summary>
    /// 审核记录编号。
    /// </summary>
    public string AuditRecordNo { get; init; } = string.Empty;

    public long DriverId { get; init; }

    /// <summary>
    /// 1 提交、2 通过、3 拒绝、4 重新提交。
    /// </summary>
    public AuditActionType AuditAction { get; init; }

    public DriverAuditStatus? PreviousAuditStatus { get; init; }

    public DriverAuditStatus CurrentAuditStatus { get; init; }

    public string? AuditRemark { get; init; }

    public long? OperatorUserId { get; init; }

    /// <summary>
    /// 1 普通用户、2 平台后台管理员、3 系统。
    /// </summary>
    public AuditOperatorType OperatorType { get; init; }

    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// 司机审核历史查询结果。
/// </summary>
public sealed class DriverAuditHistoryDto
{
    public long DriverId { get; init; }

    public IReadOnlyList<DriverAuditRecordDto> Items { get; init; }
        = Array.Empty<DriverAuditRecordDto>();
}

/// <summary>
/// 待审核司机分页查询结果。
/// </summary>
public sealed class PendingDriverAuditPageDto
{
    public IReadOnlyList<DriverDto> Items { get; init; }
        = Array.Empty<DriverDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}

/// <summary>
/// 司机档案人工审核开关状态。
/// </summary>
public sealed class DriverAuditToggleStateDto
{
    /// <summary>
    /// 人工审核是否开启。
    /// false 表示自动审核通过（默认状态）。
    /// </summary>
    public bool ManualAuditEnabled { get; init; }
}

/// <summary>
/// 一键自动通过存量待审核司机档案结果。
/// </summary>
public sealed class AutoApprovePendingResultDto
{
    /// <summary>
    /// 本次自动通过的档案数量。
    /// </summary>
    public int ApprovedCount { get; init; }
}
