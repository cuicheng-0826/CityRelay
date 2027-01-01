using CityRelay.Application.Auth;
using CityRelay.Domain.Entities.Users;
using CityRelay.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace CityRelay.Infrastructure.Services.Auth;

/// <summary>
/// 用户登录会话与令牌签发器（DB01）。
/// <see cref="AuthService"/> 与 <see cref="WechatAuthService"/> 共用，
/// 保证两条登录通道的令牌与会话语义一致。
/// </summary>
public sealed class UserSessionIssuer
{
    private readonly SecurityCryptoService _crypto;
    private readonly SecurityOptions _options;

    public UserSessionIssuer(
        SecurityCryptoService crypto,
        IOptions<SecurityOptions> options)
    {
        _crypto = crypto;
        _options = options.Value;
    }

    public (AuthTokenResponse Response, UserSession Session) CreateSessionAndTokens(
        User user,
        DateTime now,
        string? clientIp,
        string? userAgent)
    {
        var (accessToken, accessExpiresAt) = _crypto.IssueAccessToken(
            user.Id,
            user.UserNo,
            user.Nickname,
            now);

        var refreshToken = _crypto.GenerateRefreshToken();
        var refreshExpiresAt = now.AddDays(_options.RefreshTokenDays);

        var session = new UserSession
        {
            SessionNo = GenerateNo("S"),
            UserId = user.Id,
            RefreshTokenHash = _crypto.HashRefreshToken(refreshToken),
            ExpiresAt = refreshExpiresAt,
            CreatedAt = now,
            ClientIp = clientIp,
            UserAgent = userAgent
        };

        var response = new AuthTokenResponse(
            user.Id,
            user.UserNo,
            user.Nickname,
            accessToken,
            accessExpiresAt,
            refreshToken,
            refreshExpiresAt);

        return (response, session);
    }

    public static string GenerateNo(string prefix)
    {
        return $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
