using CityRelay.Application.Drivers.Models;
using CityRelay.Domain.Enums;

namespace CityRelay.Application.Drivers;

/// <summary>
/// 司机档案管理服务。
/// </summary>
public interface IDriverManagementService
{
    /// <summary>
    /// 建立司机档案。
    /// 同一用户只能有一份司机主资料。
    /// </summary>
    Task<long> CreateAsync(
        long userId,
        CreateDriverRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询本人司机档案。
    /// </summary>
    Task<DriverDto?> GetByIdAsync(
        long userId,
        long driverId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 按用户查询司机档案。
    /// 一个用户最多对应一份司机主资料。
    /// </summary>
    Task<DriverDto?> GetByUserIdAsync(
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改司机资料。
    /// 资料变更后审核状态重置为未提交。
    /// </summary>
    Task UpdateAsync(
        long userId,
        long driverId,
        UpdateDriverRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 变更司机业务状态（正常 / 禁用 / 注销）。
    /// </summary>
    /// <remarks>
    /// 本接口为司机本人自助入口，只允许将本人档案置为注销。
    /// 禁用与恢复正常属于平台侧动作，通过
    /// <see cref="ChangeStatusByPlatformAsync"/> 由持有 DRIVER_AUDIT 权限的后台人员执行。
    /// </remarks>
    Task ChangeStatusAsync(
        long userId,
        long driverId,
        DriverStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 平台侧变更司机业务状态（仅支持禁用与恢复正常）。
    /// 要求操作人持有 DRIVER_AUDIT 权限，成功后写入审计日志。
    /// </summary>
    Task ChangeStatusByPlatformAsync(
        long operatorUserId,
        long driverId,
        DriverStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);
}
