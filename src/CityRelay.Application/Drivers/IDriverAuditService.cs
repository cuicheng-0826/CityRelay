using CityRelay.Application.Drivers.Models;

namespace CityRelay.Application.Drivers;

/// <summary>
/// 司机资料审核服务。
/// </summary>
public interface IDriverAuditService
{
    /// <summary>
    /// 提交司机资料审核。
    /// 仅未提交或已拒绝状态允许提交。
    /// </summary>
    Task SubmitAsync(
        long userId,
        long driverId,
        SubmitDriverAuditRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核通过司机资料。
    /// </summary>
    Task ApproveAsync(
        long auditorUserId,
        long driverId,
        ReviewDriverRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核拒绝司机资料。必须填写审核意见。
    /// </summary>
    Task RejectAsync(
        long auditorUserId,
        long driverId,
        ReviewDriverRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询待审核司机。要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<PendingDriverAuditPageDto> GetPendingPageAsync(
        long auditorUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询本人司机档案的审核历史。
    /// 非本人访问时返回 null。
    /// </summary>
    Task<DriverAuditHistoryDto?> GetHistoryAsync(
        long userId,
        long driverId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询司机档案人工审核开关状态。要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<DriverAuditToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 一键自动通过全部存量待审核司机档案。
    /// 仅当人工审核开关未启用时允许执行；要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<AutoApprovePendingResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);
}
