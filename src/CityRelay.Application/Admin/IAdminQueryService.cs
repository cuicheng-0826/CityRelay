using CityRelay.Application.Admin.Models;

namespace CityRelay.Application.Admin;

/// <summary>
/// 平台后台数据列表查询服务（用户、司机、订单/成交记录）。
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
    /// 分页查询全部订单（撮合成交记录；支持关键字、成交状态筛选与基础排序）。
    /// 要求操作人持有 DEAL_MANAGE 权限。
    /// </summary>
    Task<AdminDealPageDto> GetDealsPageAsync(
        long operatorUserId,
        AdminDealQueryRequest request,
        CancellationToken cancellationToken = default);
}
