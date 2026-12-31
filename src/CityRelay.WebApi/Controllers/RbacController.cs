using CityRelay.Application.Rbac;
using CityRelay.Application.Rbac.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 后台角色与权限管理接口（RBAC）。
/// 所有接口要求调用者持有 RBAC_MANAGE 权限。
/// </summary>
[ApiController]
[Route("api/rbac")]
public sealed class RbacController : CityRelayControllerBase
{
    private readonly IRbacService _rbacService;
    private readonly CurrentUserContext _currentUser;

    public RbacController(
        IRbacService rbacService,
        CurrentUserContext currentUser)
    {
        _rbacService = rbacService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 查询全部后台角色。
    /// </summary>
    [HttpGet("roles")]
    public Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.GetRolesAsync(operatorUserId, cancellationToken));
    }

    /// <summary>
    /// 创建后台角色。
    /// </summary>
    [HttpPost("roles")]
    public Task<ActionResult<RoleDto>> CreateRole(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.CreateRoleAsync(operatorUserId, request, cancellationToken));
    }

    /// <summary>
    /// 修改后台角色名称与说明。
    /// </summary>
    [HttpPut("roles/{roleId:long}")]
    public Task<ActionResult<RoleDto>> UpdateRole(
        long roleId,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.UpdateRoleAsync(
                operatorUserId,
                roleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 启用或禁用后台角色。
    /// </summary>
    [HttpPut("roles/{roleId:long}/status")]
    public Task<ActionResult<RoleDto>> UpdateRoleStatus(
        long roleId,
        [FromBody] UpdateRoleStatusRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.UpdateRoleStatusAsync(
                operatorUserId,
                roleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询角色已分配的权限。
    /// </summary>
    [HttpGet("roles/{roleId:long}/permissions")]
    public Task<ActionResult<IReadOnlyList<RolePermissionDto>>> GetRolePermissions(
        long roleId,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.GetRolePermissionsAsync(operatorUserId, roleId, cancellationToken));
    }

    /// <summary>
    /// 为角色分配权限。
    /// </summary>
    [HttpPost("roles/{roleId:long}/permissions")]
    public Task<ActionResult<RolePermissionDto>> AssignRolePermission(
        long roleId,
        [FromBody] AssignRolePermissionRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.AssignRolePermissionAsync(
                operatorUserId,
                roleId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 撤销角色权限。
    /// </summary>
    [HttpDelete("roles/{roleId:long}/permissions/{permissionId:long}")]
    public Task<ActionResult> RevokeRolePermission(
        long roleId,
        long permissionId,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.RevokeRolePermissionAsync(
                operatorUserId,
                roleId,
                permissionId,
                cancellationToken));
    }

    /// <summary>
    /// 查询权限清单。
    /// </summary>
    [HttpGet("permissions")]
    public Task<ActionResult<IReadOnlyList<PermissionDto>>> GetPermissions(
        [FromQuery] string? moduleCode,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.GetPermissionsAsync(operatorUserId, moduleCode, cancellationToken));
    }

    /// <summary>
    /// 创建权限。
    /// </summary>
    [HttpPost("permissions")]
    public Task<ActionResult<PermissionDto>> CreatePermission(
        [FromBody] CreatePermissionRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.CreatePermissionAsync(operatorUserId, request, cancellationToken));
    }

    /// <summary>
    /// 修改权限名称与说明。
    /// </summary>
    [HttpPut("permissions/{permissionId:long}")]
    public Task<ActionResult<PermissionDto>> UpdatePermission(
        long permissionId,
        [FromBody] UpdatePermissionRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.UpdatePermissionAsync(
                operatorUserId,
                permissionId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 启用或禁用权限。
    /// </summary>
    [HttpPut("permissions/{permissionId:long}/status")]
    public Task<ActionResult<PermissionDto>> UpdatePermissionStatus(
        long permissionId,
        [FromBody] UpdatePermissionStatusRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.UpdatePermissionStatusAsync(
                operatorUserId,
                permissionId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询用户的后台角色。
    /// </summary>
    [HttpGet("users/{userId:long}/roles")]
    public Task<ActionResult<IReadOnlyList<UserRoleDto>>> GetUserRoles(
        long userId,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.GetUserRolesAsync(operatorUserId, userId, cancellationToken));
    }

    /// <summary>
    /// 为用户分配后台角色。
    /// </summary>
    [HttpPost("users/{userId:long}/roles")]
    public Task<ActionResult<UserRoleDto>> AssignUserRole(
        long userId,
        [FromBody] AssignUserRoleRequest request,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.AssignUserRoleAsync(
                operatorUserId,
                userId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 撤销用户的后台角色。
    /// </summary>
    [HttpDelete("users/{userId:long}/roles/{roleId:long}")]
    public Task<ActionResult> RevokeUserRole(
        long userId,
        long roleId,
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.RevokeUserRoleAsync(
                operatorUserId,
                userId,
                roleId,
                cancellationToken));
    }

    /// <summary>
    /// 查询当前用户的有效后台权限码集合。
    /// 仅要求已登录账户状态正常，不要求 RBAC_MANAGE；
    /// 供前端按权限决定后台菜单与操作入口的可见性（真实授权仍由各接口执行）。
    /// </summary>
    [HttpGet("me/permissions")]
    public Task<ActionResult<MyPermissionsDto>> GetMyPermissions(
        CancellationToken cancellationToken)
    {
        var operatorUserId = RequireUserId();

        return ExecuteAsync(() =>
            _rbacService.GetMyPermissionsAsync(operatorUserId, cancellationToken));
    }

    private long RequireUserId()
    {
        var userId = _currentUser.UserId;

        if (userId is null)
        {
            throw new InvalidOperationException("调用者身份无效。");
        }

        return userId.Value;
    }
}
