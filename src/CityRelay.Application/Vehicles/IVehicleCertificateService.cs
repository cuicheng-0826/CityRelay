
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
}
