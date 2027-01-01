namespace CityRelay.Application.Rbac.Models;

using CityRelay.Domain.Enums;

/// <summary>
/// 后台角色视图。
/// </summary>
public sealed class RoleDto
{
    public long Id { get; set; }

    public string RoleCode { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsSystem { get; set; }

    public BackendRoleStatus IsEnabled { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// 创建后台角色请求。
/// </summary>
public sealed class CreateRoleRequest
{
    public string RoleCode { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public string? Description { get; set; }
}

/// <summary>
/// 修改后台角色请求（角色编码不可修改）。
/// </summary>
public sealed class UpdateRoleRequest
{
    public string RoleName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// 启用或禁用后台角色请求。
/// </summary>
public sealed class UpdateRoleStatusRequest
{
    public BackendRoleStatus Status { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// 权限视图。
/// </summary>
public sealed class PermissionDto
{
    public long Id { get; set; }

    public string PermissionCode { get; set; } = string.Empty;

    public string PermissionName { get; set; } = string.Empty;

    public string ModuleCode { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// 创建权限请求。
/// </summary>
public sealed class CreatePermissionRequest
{
    public string PermissionCode { get; set; } = string.Empty;

    public string PermissionName { get; set; } = string.Empty;

    public string ModuleCode { get; set; } = string.Empty;

    public string? Description { get; set; }
}

/// <summary>
/// 修改权限请求（权限编码不可修改）。
/// </summary>
public sealed class UpdatePermissionRequest
{
    public string PermissionName { get; set; } = string.Empty;

    public string? Description { get; set; }
}

/// <summary>
/// 启用或禁用权限请求。
/// </summary>
public sealed class UpdatePermissionStatusRequest
{
    public bool IsEnabled { get; set; }
}

/// <summary>
/// 为用户分配后台角色请求。
/// </summary>
public sealed class AssignUserRoleRequest
{
    public long RoleId { get; set; }
}

/// <summary>
/// 为角色分配权限请求。
/// </summary>
public sealed class AssignRolePermissionRequest
{
    public long PermissionId { get; set; }
}

/// <summary>
/// 角色权限关联视图。
/// </summary>
public sealed class RolePermissionDto
{
    public long RoleId { get; set; }

    public long PermissionId { get; set; }

    public string PermissionCode { get; set; } = string.Empty;

    public string PermissionName { get; set; } = string.Empty;

    public string ModuleCode { get; set; } = string.Empty;

    public bool IsPermissionEnabled { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// 用户角色关联视图。
/// </summary>
public sealed class UserRoleDto
{
    public long UserId { get; set; }

    public long RoleId { get; set; }

    public string RoleCode { get; set; } = string.Empty;

    public string RoleName { get; set; } = string.Empty;

    public BackendRoleStatus RoleStatus { get; set; }

    public long? AssignedByUserId { get; set; }

    public DateTime AssignedAt { get; set; }
}

/// <summary>
/// 当前用户的有效后台权限码与角色码集合。
/// 仅包含经启用状态后台角色获得的启用状态权限，以及用户持有的启用状态后台角色编码。
/// </summary>
public sealed class MyPermissionsDto
{
    public IReadOnlyList<string> PermissionCodes { get; init; }
        = Array.Empty<string>();

    public IReadOnlyList<string> RoleCodes { get; init; }
        = Array.Empty<string>();
}
