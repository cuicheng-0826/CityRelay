
namespace CityRelay.Domain.Entities.Users;

/// <summary>
/// 用户第三方或平台登录身份。
/// 对应数据库表：UserIdentities
/// </summary>
public class UserIdentity
{
    /// <summary>
    /// 主键。
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 所属用户 ID。
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 身份提供方编码。
    /// 例如：PHONE、WECHAT。
    /// </summary>
    public string ProviderCode { get; set; } = null!;

    /// <summary>
    /// 身份所属应用范围。
    /// 用于区分不同应用下的身份。
    /// </summary>
    public string ProviderAppScope { get; set; } = null!;

    /// <summary>
    /// 身份原始标识的加密数据。
    /// 不允许直接存储手机号等敏感明文。
    /// </summary>
    public byte[] IdentityValueCiphertext { get; set; } = null!;

    /// <summary>
    /// 身份标识的 HMAC-SHA256 摘要。
    /// 用于安全查重，不可使用普通 SHA256 替代。
    /// </summary>
    public byte[] IdentityLookupHash { get; set; } = null!;

    /// <summary>
    /// 身份状态：
    /// 1 正常
    /// 2 已解绑
    /// </summary>
    public byte IdentityStatus { get; set; } = 1;

    /// <summary>
    /// 身份验证通过时间（UTC）。
    /// </summary>
    public DateTime? VerifiedAt { get; set; }

    /// <summary>
    /// 绑定时间（UTC）。
    /// </summary>
    public DateTime BoundAt { get; set; }

    /// <summary>
    /// 解绑时间（UTC）。
    /// </summary>
    public DateTime? UnboundAt { get; set; }

    /// <summary>
    /// 创建时间（UTC）。
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 更新时间（UTC）。
    /// </summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// SQL Server ROWVERSION 并发控制字段。
    /// </summary>
    public byte[] RowVersion { get; set; } = null!;

    /// <summary>
    /// 所属用户。
    /// </summary>
    public User User { get; set; } = null!;
}