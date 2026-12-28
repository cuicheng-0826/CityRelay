
namespace CityRelay.Domain.Entities.Users;

/// <summary>
/// 用户登录会话。
/// 对应数据库表：UserSessions
/// </summary>
public class UserSession
{
    /// <summary>
    /// 主键。
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 会话业务编号。
    /// </summary>
    public string SessionNo { get; set; } = null!;

    /// <summary>
    /// 所属用户 ID。
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 会话族 ID。
    /// 用于关联 Refresh Token 轮换产生的会话。
    /// </summary>
    public Guid SessionFamilyId { get; set; }

    /// <summary>
    /// Refresh Token 的 SHA256 摘要。
    /// 只存摘要，不存原始 Token。
    /// </summary>
    public byte[] RefreshTokenHash { get; set; } = null!;

    /// <summary>
    /// 会话过期时间（UTC）。
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// 会话创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 最近使用时间（UTC）。
    /// </summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>
    /// 撤销时间（UTC）。
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// 替换当前会话的新会话 ID。
    /// </summary>
    public long? ReplacedBySessionId { get; set; }

    /// <summary>
    /// 客户端 IP 地址。
    /// </summary>
    public string? ClientIp { get; set; }

    /// <summary>
    /// 客户端 User-Agent。
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// 设备名称。
    /// </summary>
    public string? DeviceName { get; set; }

    /// <summary>
    /// SQL Server ROWVERSION 并发控制字段。
    /// </summary>
    public byte[] RowVersion { get; set; } = null!;

    /// <summary>
    /// 所属用户。
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// 被当前会话替换的新会话。
    /// </summary>
    public UserSession? ReplacedBySession { get; set; }

    /// <summary>
    /// 替换当前会话的旧会话。
    /// </summary>
    public UserSession? ReplacesSession { get; set; }
}