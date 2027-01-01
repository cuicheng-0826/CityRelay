namespace CityRelay.Application.Drivers.Models;

/// <summary>
/// 司机资格判定单项结果。
/// </summary>
public sealed class DriverQualificationCheckDto
{
    /// <summary>
    /// 判定项编码。
    /// </summary>
    public string Code { get; init; } = string.Empty;

    /// <summary>
    /// 判定项名称。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 是否满足。
    /// </summary>
    public bool Passed { get; init; }

    /// <summary>
    /// 判定说明。未满足时给出失败原因。
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// 补充指引。未满足时给出补足条件所需的具体操作指引。
    /// </summary>
    public string? Guidance { get; init; }
}

/// <summary>
/// 司机资格判定结论。
/// </summary>
public sealed class DriverQualificationDto
{
    /// <summary>
    /// 用户主键。
    /// </summary>
    public long UserId { get; init; }

    /// <summary>
    /// 司机档案主键。未建立档案时为 null。
    /// </summary>
    public long? DriverId { get; init; }

    /// <summary>
    /// 是否满足报价资格。
    /// </summary>
    public bool IsQualified { get; init; }

    /// <summary>
    /// 逐项判定依据。
    /// </summary>
    public IReadOnlyList<DriverQualificationCheckDto> Checks { get; init; }
        = Array.Empty<DriverQualificationCheckDto>();

    /// <summary>
    /// 未通过的判定项名称汇总。
    /// </summary>
    public IReadOnlyList<string> FailedItems { get; init; }
        = Array.Empty<string>();

    /// <summary>
    /// 30 天内即将到期的有效证件提醒（非阻断）。
    /// </summary>
    public IReadOnlyList<string> ExpiringCertificates { get; init; }
        = Array.Empty<string>();
}
