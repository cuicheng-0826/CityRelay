
using CityRelay.Application.Vehicles.Models;

namespace CityRelay.Application.Vehicles;

/// <summary>
/// 车辆审核服务。
/// </summary>
public interface IVehicleAuditService
{
    /// <summary>
    /// 货主提交车辆审核。
    /// </summary>
    Task SubmitAsync(
        long ownerUserId,
        long vehicleId,
        SubmitVehicleAuditRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 后台审核人员审核通过车辆。
    /// </summary>
    Task ApproveAsync(
        long auditorUserId,
        long vehicleId,
        ReviewVehicleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 后台审核人员拒绝车辆审核。
    /// </summary>
    Task RejectAsync(
        long auditorUserId,
        long vehicleId,
        ReviewVehicleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询待审核车辆分页列表。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task<PendingVehicleAuditPageDto> GetPendingPageAsync(
        long auditorUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 货主查询本人车辆的审核历史。
    /// </summary>
    Task<VehicleAuditHistoryDto?> GetHistoryAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询车辆资料人工审核开关状态。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task<VehicleAuditToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 一键自动通过存量待审核车辆。
    /// 仅当人工审核开关未启用时允许执行；要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task<AutoApprovePendingVehiclesResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);
}
