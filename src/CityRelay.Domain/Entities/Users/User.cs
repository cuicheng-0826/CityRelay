using CityRelay.Domain.Entities.Permissions;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Users;

/// <summary>
/// 平台个人用户。
/// 对应数据库表：Users
/// </summary>
public class User
{
    /// <summary>
    /// 用户主键。
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 用户业务编号。
    /// </summary>
    public string UserNo { get; set; } = null!;

    /// <summary>
    /// 用户昵称。
    /// </summary>
    public string Nickname { get; set; } = null!;

    /// <summary>
    /// 用户头像文件 ID。
    /// 对应 FileRecords.Id。
    /// </summary>
    public long? AvatarFileId { get; set; }

    /// <summary>
    /// 登录密码摘要（PBKDF2-HMAC-SHA256，带随机盐，格式见 PasswordHasher）。
    /// 为空表示尚未设置密码；不得保存明文或可逆加密结果。
    /// </summary>
    public byte[]? PasswordHash { get; set; }

    /// <summary>
    /// 用户状态：
    /// 1 正常
    /// 2 禁用
    /// 3 注销
    /// </summary>
    public UserStatus UserStatus { get; set; } = UserStatus.Normal;

    /// <summary>
    /// 创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 更新时间（UTC）。
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// 最近登录时间（UTC）。
    /// </summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// SQL Server ROWVERSION 并发控制字段。
    /// </summary>
    public byte[] RowVersion { get; set; } = null!;

    /// <summary>
    /// 用户绑定的登录身份。
    /// </summary>
    public ICollection<UserIdentity> Identities { get; set; }
        = new List<UserIdentity>();

    /// <summary>
    /// 用户登录会话。
    /// </summary>
    public ICollection<UserSession> Sessions { get; set; }
        = new List<UserSession>();

    /// <summary>
    /// 用户拥有的平台后台角色。
    /// </summary>
    public ICollection<UserRole> UserRoles { get; set; }
        = new List<UserRole>();
}