using CityRelay.Domain.Entities.Users;

namespace CityRelay.Domain.Entities.Permissions;

/// <summary>
/// 用户与后台角色关联。
/// 对应数据库表：UserRoles
/// </summary>
public class UserRole
{
    /// <summary>
    /// 用户 ID。
    /// 与 RoleId 组成联合主键。
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 角色 ID。
    /// 与 UserId 组成联合主键。
    /// </summary>
    public long RoleId { get; set; }

    /// <summary>
    /// 分配人用户 ID。
    /// </summary>
    public long? AssignedByUserId { get; set; }

    /// <summary>
    /// 授权时间（UTC）。
    /// </summary>
    public DateTime AssignedAt { get; set; }

    public User User { get; set; } = null!;

    public Role Role { get; set; } = null!;

    public User? AssignedByUser { get; set; }
}