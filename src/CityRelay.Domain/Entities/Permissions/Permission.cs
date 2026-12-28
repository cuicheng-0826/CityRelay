namespace CityRelay.Domain.Entities.Permissions;

/// <summary>
/// 平台后台权限定义。
/// 对应数据库表：Permissions
/// </summary>
public class Permission
{
    public long Id { get; set; }

    /// <summary>
    /// 权限唯一编码。
    /// 例如：freight.audit、user.view。
    /// </summary>
    public string PermissionCode { get; set; } = null!;

    /// <summary>
    /// 权限名称。
    /// </summary>
    public string PermissionName { get; set; } = null!;

    /// <summary>
    /// 所属功能模块编码。
    /// </summary>
    public string ModuleCode { get; set; } = null!;

    /// <summary>
    /// 权限说明。
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public ICollection<RolePermission> RolePermissions { get; set; }
        = new List<RolePermission>();
}