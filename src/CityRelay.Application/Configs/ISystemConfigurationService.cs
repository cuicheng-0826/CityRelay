using CityRelay.Application.Configs.Models;

namespace CityRelay.Application.Configs;

/// <summary>
/// 系统配置管理服务（DB13）。
/// 仅管理非秘密系统配置，秘密凭据一律拒绝。
/// </summary>
public interface ISystemConfigurationService
{
    /// <summary>
    /// 创建系统配置。仅平台管理员可执行。
    /// </summary>
    Task<SystemConfigurationDto> CreateAsync(
        long operatorUserId,
        CreateSystemConfigurationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改系统配置。仅平台管理员可执行，要求 RowVersion 并发控制。
    /// </summary>
    Task<SystemConfigurationDto> UpdateAsync(
        long operatorUserId,
        long configurationId,
        UpdateSystemConfigurationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询单条系统配置。平台管理员与平台审核员可查看。
    /// </summary>
    Task<SystemConfigurationDto> GetAsync(
        long operatorUserId,
        long configurationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询系统配置。平台管理员与平台审核员可查看。
    /// </summary>
    Task<SystemConfigurationPageDto> GetListAsync(
        long operatorUserId,
        SystemConfigurationQueryRequest request,
        CancellationToken cancellationToken = default);
}
