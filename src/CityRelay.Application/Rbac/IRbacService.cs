using CityRelay.Application.Rbac.Models;

namespace CityRelay.Application.Rbac;

/// <summary>
/// 后台角色与权限管理服务（RBAC）。
/// 所有操作均要求操作人账户状态正常且持有 RBAC_MANAGE 权限；
/// 写操作与审计日志在同一事务提交。
/// </summary>
public interface IRbacService
{
    /// <summary>
    /// 查询全部后台角色。
    /// </summary>
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 创建后台角色。
    /// </summary>
    Task<RoleDto> CreateRoleAsync(
        long operatorUserId,
        CreateRoleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改后台角色名称与说明。
    /// </summary>
    Task<RoleDto> UpdateRoleAsync(
        long operatorUserId,
        long roleId,
        UpdateRoleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 启用或禁用后台角色。
    /// </summary>
    Task<RoleDto> UpdateRoleStatusAsync(
        long operatorUserId,
        long roleId,
        UpdateRoleStatusRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询权限清单。
    /// </summary>
    Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(
        long operatorUserId,
        string? moduleCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 创建权限。
    /// </summary>
    Task<PermissionDto> CreatePermissionAsync(
        long operatorUserId,
        CreatePermissionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改权限名称与说明。
    /// </summary>
    Task<PermissionDto> UpdatePermissionAsync(
        long operatorUserId,
        long permissionId,
        UpdatePermissionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 启用或禁用权限。
    /// </summary>
    Task<PermissionDto> UpdatePermissionStatusAsync(
        long operatorUserId,
        long permissionId,
        UpdatePermissionStatusRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询角色已分配的权限。
    /// </summary>
    Task<IReadOnlyList<RolePermissionDto>> GetRolePermissionsAsync(
        long operatorUserId,
        long roleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 为角色分配权限。
    /// </summary>
    Task<RolePermissionDto> AssignRolePermissionAsync(
        long operatorUserId,
        long roleId,
        AssignRolePermissionRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 撤销角色权限。
    /// </summary>
    Task RevokeRolePermissionAsync(
        long operatorUserId,
        long roleId,
        long permissionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询用户的后台角色。
    /// </summary>
    Task<IReadOnlyList<UserRoleDto>> GetUserRolesAsync(
        long operatorUserId,
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 为用户分配后台角色。
    /// </summary>
    Task<UserRoleDto> AssignUserRoleAsync(
        long operatorUserId,
        long userId,
        AssignUserRoleRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 撤销用户的后台角色。
    /// </summary>
    Task RevokeUserRoleAsync(
        long operatorUserId,
        long userId,
        long roleId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询当前用户的有效后台权限码集合。
    /// 仅要求调用者账户正常，不要求 RBAC_MANAGE；
    /// 结果只包含经启用后台角色获得的启用权限，供前端按权限展示菜单与操作入口。
    /// </summary>
    Task<MyPermissionsDto> GetMyPermissionsAsync(
        long userId,
        CancellationToken cancellationToken = default);
}
