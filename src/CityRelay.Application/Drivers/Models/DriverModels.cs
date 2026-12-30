using CityRelay.Domain.Enums;

namespace CityRelay.Application.Drivers.Models;

/// <summary>
/// 建立司机档案请求。
/// </summary>
public sealed class CreateDriverRequest
{
    /// <summary>
    /// 司机姓名。
    /// </summary>
    public string DriverName { get; init; } = string.Empty;
}

/// <summary>
/// 修改司机资料请求。
/// </summary>
public sealed class UpdateDriverRequest
{
    /// <summary>
    /// 司机姓名。
    /// </summary>
    public string DriverName { get; init; } = string.Empty;

    /// <summary>
    /// 修改前读取到的司机 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 司机档案详情。
/// </summary>
public sealed class DriverDto
{
    public long Id { get; init; }

    /// <summary>
    /// 司机业务编号。
    /// </summary>
    public string DriverNo { get; init; } = string.Empty;

    /// <summary>
    /// 关联的个人用户 ID。
    /// </summary>
    public long UserId { get; init; }

    /// <summary>
    /// 司机姓名。
    /// </summary>
    public string DriverName { get; init; } = string.Empty;

    /// <summary>
    /// 司机业务状态：1 正常、2 禁用、3 注销。
    /// </summary>
    public DriverStatus DriverStatus { get; init; }

    /// <summary>
    /// 司机审核状态：1 未提交、2 待审核、3 通过、4 拒绝。
    /// </summary>
    public DriverAuditStatus AuditStatus { get; init; }

    /// <summary>
    /// 最近审核意见。
    /// </summary>
    public string? LastAuditRemark { get; init; }

    public long? LastAuditedByUserId { get; init; }

    public DateTime? LastAuditedAt { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public byte[] RowVersion { get; init; } = [];
}
