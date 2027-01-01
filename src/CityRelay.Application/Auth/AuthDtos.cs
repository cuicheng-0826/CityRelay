namespace CityRelay.Application.Auth;

/// <summary>
/// 个人用户注册请求。
/// </summary>
public sealed record RegisterRequest(
    string ProviderCode,
    string ProviderAppScope,
    string IdentityValue,
    string Nickname,
    string Password,
    string? ClientIp = null,
    string? UserAgent = null);

/// <summary>
/// 个人用户登录请求。
/// </summary>
public sealed record LoginRequest(
    string ProviderCode,
    string ProviderAppScope,
    string IdentityValue,
    string Password,
    string? ClientIp = null,
    string? UserAgent = null);

/// <summary>
/// 微信小程序登录请求：以 <c>wx.login</c> 的临时 code 换取身份。
/// </summary>
public sealed record WechatLoginRequest(
    string Code,
    string? Nickname = null,
    string? ClientIp = null,
    string? UserAgent = null);

/// <summary>
/// 刷新令牌请求。
/// </summary>
public sealed record RefreshTokenRequest(
    string RefreshToken,
    string? ClientIp = null,
    string? UserAgent = null);

/// <summary>
/// 退出登录请求。
/// </summary>
public sealed record LogoutRequest(
    long UserId,
    string? RefreshToken = null,
    bool RevokeAllSessions = false);

/// <summary>
/// 认证令牌响应。
/// </summary>
public sealed record AuthTokenResponse(
    long UserId,
    string UserNo,
    string Nickname,
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);
