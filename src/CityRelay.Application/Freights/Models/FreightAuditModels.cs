using CityRelay.Domain.Enums;

namespace CityRelay.Application.Freights.Models;

/// <summary>
/// 提交货源审核请求。
/// </summary>
public sealed class SubmitFreightAuditRequest
{
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 货源审核处理请求。
/// </summary>
public sealed class ReviewFreightRequest
{
    public string? AuditRemark { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 货源审核记录 DTO。
/// </summary>
public sealed class FreightAuditRecordDto
{
    public long Id { get; init; }

    public string AuditRecordNo { get; init; } = string.Empty;

    public long FreightId { get; init; }

    public int FreightVersion { get; init; }

    public AuditActionType AuditAction { get; init; }

    public FreightAuditStatus? PreviousAuditStatus { get; init; }

    public FreightAuditStatus CurrentAuditStatus { get; init; }

    public string? AuditRemark { get; init; }

    public long? OperatorUserId { get; init; }

    public AuditOperatorType OperatorType { get; init; }

    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// 待审核货源分页结果。
/// </summary>
public sealed class FreightAuditPageDto
{
    public IReadOnlyList<FreightAuditPendingItemDto> Items { get; init; } = [];

    public int TotalCount { get; init; }

    public int PageIndex { get; init; }

    public int PageSize { get; init; }
}

/// <summary>
/// 待审核货源列表项。
/// </summary>
public sealed class FreightAuditPendingItemDto
{
    public long Id { get; init; }

    public string FreightNo { get; init; } = string.Empty;

    public long PublisherUserId { get; init; }

    public string FreightTitle { get; init; } = string.Empty;

    public string CargoName { get; init; } = string.Empty;

    public FreightVisibilityType VisibilityType { get; init; }

    public FreightStatus FreightStatus { get; init; }

    public FreightAuditStatus AuditStatus { get; init; }

    public int FreightVersion { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}
