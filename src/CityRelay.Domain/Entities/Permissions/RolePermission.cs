namespace CityRelay.Domain.Entities.Permissions;

/// <summary>
/// 角色与权限关联。
/// 对应数据库表：RolePermissions
/// </summary>
public class RolePermission
{
    /// <summary>
    /// 角色 ID。
    /// 与 PermissionId 组成联合主键。
    /// </summary>
    public long RoleId { get; set; }

    /// <summary>
    /// 权限 ID。
    /// 与 RoleId 组成联合主键。
    /// </summary>
    public long PermissionId { get; set; }

    /// <summary>
    /// 关联创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    public Role Role { get; set; } = null!;

    public Permission Permission { get; set; } = null!;
}