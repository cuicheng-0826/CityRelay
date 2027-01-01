using CityRelay.Application.Admin.Models;

namespace CityRelay.Application.Admin;

/// <summary>
/// 平台后台数据列表查询服务（用户、司机、货源、订单/成交记录）。
/// 仅提供只读分页查询，按对应模块权限码判定访问资格。
/// </summary>
public interface IAdminQueryService
{
    /// <summary>
    /// 分页查询全部用户（支持关键字、账户状态筛选与基础排序）。
    /// 要求操作人持有 RBAC_MANAGE 权限。
    /// </summary>
    Task<AdminUserPageDto> GetUsersPageAsync(
        long operatorUserId,
        AdminUserQueryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询全部司机档案（含已注销历史档案；支持关键字、状态筛选与基础排序）。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<AdminDriverPageDto> GetDriversPageAsync(
        long operatorUserId,
        AdminDriverQueryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询单个司机档案详情及其关联证件列表（无证件时为空列表）。
    /// 要求操作人持有 DRIVER_AUDIT 权限；司机不存在时抛出 <see cref="KeyNotFoundException"/>。
    /// </summary>
    Task<AdminDriverDetailDto> GetDriverDetailAsync(
        long operatorUserId,
        long driverId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询全部订单（撮合成交记录；支持关键字、成交状态筛选与基础排序）。
    /// 要求操作人持有 DEAL_MANAGE 权限。
    /// </summary>
    Task<AdminDealPageDto> GetDealsPageAsync(
        long operatorUserId,
        AdminDealQueryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询司机证件审核列表（含历史版本；支持司机姓名、手机号、证件状态与更新时间范围筛选）。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<AdminDriverCertificatePageDto> GetDriverCertificatesPageAsync(
        long operatorUserId,
        AdminDriverCertificateQueryRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询全部货源（只读；支持关键字、货源状态与审核状态筛选及基础排序）。
    /// 要求操作人持有 FREIGHT_AUDIT 权限。
    /// </summary>
    Task<AdminFreightPageDto> GetFreightsPageAsync(
        long operatorUserId,
        AdminFreightQueryRequest request,
        CancellationToken cancellationToken = default);
}
