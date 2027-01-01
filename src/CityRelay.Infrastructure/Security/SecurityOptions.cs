namespace CityRelay.Infrastructure.Security;

/// <summary>
/// 安全与认证配置项（密钥必须通过环境变量或安全配置提供）。
/// </summary>
public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    /// <summary>
    /// JWT 签名密钥（至少 32 字节）。
    /// </summary>
    public string JwtSigningKey { get; set; } =
        "CityRelay-Dev-Only-Jwt-Signing-Key-32Bytes!";

    public string JwtIssuer { get; set; } = "CityRelay";

    public string JwtAudience { get; set; } = "CityRelay.Clients";

    public int AccessTokenMinutes { get; set; } = 30;

    public int RefreshTokenDays { get; set; } = 14;

    /// <summary>
    /// 敏感字段 HMAC-SHA256 密钥（Base64 或 UTF-8 字符串）。
    /// </summary>
    public string HmacKey { get; set; } =
        "CityRelay-Dev-Only-Hmac-Key-32Bytes-Long!";

    /// <summary>
    /// 敏感字段 AES-256-GCM 加密密钥（32 字节 UTF-8 或 Base64）。
    /// </summary>
    public string EncryptionKey { get; set; } =
        "CityRelay-Dev-Only-Aes256-Key-32";

    /// <summary>
    /// 微信小程序登录配置（两者均未配置时微信登录不可用）。
    /// </summary>
    public WechatLoginOptions Wechat { get; set; } = new();
}

/// <summary>
/// 微信小程序登录凭据。
/// </summary>
public sealed class WechatLoginOptions
{
    /// <summary>
    /// 小程序 AppId。
    /// </summary>
    public string AppId { get; set; } = string.Empty;

    /// <summary>
    /// 小程序 AppSecret。
    /// </summary>
    public string AppSecret { get; set; } = string.Empty;
}
