using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Permissions;

/// <summary>
/// 平台后台角色。
/// 对应数据库表：Roles
/// </summary>
public class Role
{
    public long Id { get; set; }

    /// <summary>
    /// 角色编码，例如 PLATFORM_ADMIN。
    /// </summary>
    public string RoleCode { get; set; } = null!;

    /// <summary>
    /// 角色名称。
    /// </summary>
    public string RoleName { get; set; } = null!;

    /// <summary>
    /// 角色说明。
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 是否为系统内置角色。
    /// </summary>
    public bool IsSystem { get; set; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public BackendRoleStatus IsEnabled { get; set; } = BackendRoleStatus.Enabled;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public ICollection<UserRole> UserRoles { get; set; }
        = new List<UserRole>();

    public ICollection<RolePermission> RolePermissions { get; set; }
        = new List<RolePermission>();
}