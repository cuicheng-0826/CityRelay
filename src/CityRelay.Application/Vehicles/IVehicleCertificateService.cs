
using CityRelay.Application.Vehicles.Models;

namespace CityRelay.Application.Vehicles;

/// <summary>
/// 车辆证件管理服务。
/// </summary>
public interface IVehicleCertificateService
{
    /// <summary>
    /// 新增车辆证件。
    /// </summary>
    Task<long> CreateAsync(
        long ownerUserId,
        long vehicleId,
        CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改未提交或审核拒绝的证件。
    /// </summary>
    Task UpdateAsync(
        long ownerUserId,
        long certificateId,
        UpdateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 为已有证件创建新版本。
    /// 原版本保留为历史记录。
    /// </summary>
    Task<long> CreateNewVersionAsync(
        long ownerUserId,
        long certificateId,
        CreateVehicleCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询证件详情。
    /// 仅允许所属车辆所有人访问。
    /// </summary>
    Task<VehicleCertificateDto?> GetByIdAsync(
        long ownerUserId,
        long certificateId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询车辆全部证件版本。
    /// 包含当前版本和历史版本。
    /// </summary>
    Task<VehicleCertificateListDto?> GetByVehicleAsync(
        long ownerUserId,
        long vehicleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 提交车辆证件审核。
    /// 仅当前版本、未提交或审核拒绝的证件允许提交。
    /// </summary>
    Task SubmitAuditAsync(
        long ownerUserId,
        long certificateId,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核通过车辆证件。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task ApproveAsync(
        long auditorUserId,
        long certificateId,
        ReviewVehicleCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核拒绝车辆证件。要求操作人持有 VEHICLE_AUDIT 权限，且必须填写审核意见。
    /// </summary>
    Task RejectAsync(
        long auditorUserId,
        long certificateId,
        ReviewVehicleCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询待审核车辆证件。要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task<PendingVehicleCertificateAuditPageDto> GetPendingPageAsync(
        long auditorUserId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询车辆证件人工审核开关状态与当前待审核数量。
    /// 要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task<VehicleCertificateToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 一键自动通过存量待审核车辆证件（仅当前版本）。
    /// 仅当人工审核开关未启用时允许执行；要求操作人持有 VEHICLE_AUDIT 权限。
    /// </summary>
    Task<AutoApprovePendingVehicleCertificatesResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);
}
