using System.Data;
using CityRelay.Application.Auth;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CityRelay.Infrastructure.Services.Auth;

/// <summary>
/// 微信小程序登录服务实现（DB01 身份体系）。
/// 以 <c>wx.login</c> 的 code 经 jscode2session 换取 openid，
/// 以 <c>ProviderCode=WECHAT</c>、<c>ProviderAppScope=CITYRELAY_MINI</c>
/// 解析或自动创建登录身份。
/// </summary>
public sealed class WechatAuthService : IWechatAuthService
{
    /// <summary>
    /// 微信身份在小程序端的应用范围。
    /// </summary>
    public const string ProviderAppScope = "CITYRELAY_MINI";

    /// <summary>
    /// 微信身份的 ProviderCode。
    /// </summary>
    public const string ProviderCode = "WECHAT";

    private const int MaxCodeLength = 512;
    private const int MaxNicknameLength = 30;

    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _crypto;
    private readonly UserSessionIssuer _sessionIssuer;
    private readonly IWechatApiClient _wechatApiClient;
    private readonly WechatLoginOptions _wechatOptions;

    public WechatAuthService(
        CityRelayDbContext dbContext,
        SecurityCryptoService crypto,
        UserSessionIssuer sessionIssuer,
        IWechatApiClient wechatApiClient,
        IOptions<SecurityOptions> options)
    {
        _dbContext = dbContext;
        _crypto = crypto;
        _sessionIssuer = sessionIssuer;
        _wechatApiClient = wechatApiClient;
        _wechatOptions = options.Value.Wechat;
    }

    public async Task<AuthTokenResponse> LoginAsync(
        WechatLoginRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            throw new InvalidOperationException("微信登录 code 不能为空。");

        if (request.Code.Length > MaxCodeLength)
            throw new InvalidOperationException("微信登录 code 长度超出限制。");

        if (string.IsNullOrWhiteSpace(_wechatOptions.AppId)
            || string.IsNullOrWhiteSpace(_wechatOptions.AppSecret))
            throw new InvalidOperationException("微信登录未配置，请联系管理员。");

        var session = await _wechatApiClient.CodeToSessionAsync(
            request.Code.Trim(),
            cancellationToken);

        if (session.ErrCode != 0 || string.IsNullOrWhiteSpace(session.OpenId))
            throw new InvalidOperationException("微信登录失败，请稍后重试。");

        var openid = session.OpenId.Trim();
        var identityHash = _crypto.ComputeIdentityHmac(openid);

        var identity = await _dbContext.UserIdentities
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.ProviderCode == ProviderCode
                     && x.ProviderAppScope == ProviderAppScope
                     && x.IdentityValueHash == identityHash,
                cancellationToken);

        // 身份不存在：自动注册（串行化事务防并发重复创建）。
        if (identity is null)
        {
            return await RegisterAndLoginAsync(openid, identityHash, request, cancellationToken);
        }

        var user = identity.User;

        if (user.UserStatus != UserStatus.Normal)
            throw new InvalidOperationException("当前账户已被禁用或注销，无法登录。");

        var now = DateTime.UtcNow;
        user.LastLoginAt = now;
        user.UpdatedAt = now;

        var (response, userSession) = _sessionIssuer.CreateSessionAndTokens(
            user,
            now,
            request.ClientIp,
            request.UserAgent);

        _dbContext.UserSessions.Add(userSession);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return response;
    }

    private async Task<AuthTokenResponse> RegisterAndLoginAsync(
        string openid,
        byte[] identityHash,
        WechatLoginRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var exists = await _dbContext.UserIdentities
            .AnyAsync(
                x => x.ProviderCode == ProviderCode
                     && x.ProviderAppScope == ProviderAppScope
                     && x.IdentityValueHash == identityHash,
                cancellationToken);

        if (exists)
            throw new InvalidOperationException("微信登录身份已存在，请直接登录。");

        var now = DateTime.UtcNow;
        var nickname = NormalizeNickname(request.Nickname, openid);

        // 微信账户不设置可登录密码：以不可猜测的随机值填充以满足非空约束，
        // 后续可通过绑定手机号身份并补设密码开启密码登录。
        var randomPassword = $"{Guid.NewGuid():N}{Guid.NewGuid():N}"[..32];
        var user = new User
        {
            UserNo = UserSessionIssuer.GenerateNo("U"),
            Nickname = nickname,
            PasswordHash = PasswordHasher.Hash(randomPassword),
            UserStatus = UserStatus.Normal,
            LastLoginAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var identity = new UserIdentity
        {
            UserId = user.Id,
            ProviderCode = ProviderCode,
            ProviderAppScope = ProviderAppScope,
            IdentityValueCiphertext = _crypto.EncryptSensitive(openid),
            IdentityValueHash = identityHash,
            IsVerified = true,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.UserIdentities.Add(identity);

        var (response, session) = _sessionIssuer.CreateSessionAndTokens(
            user,
            now,
            request.ClientIp,
            request.UserAgent);

        _dbContext.UserSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    private static string NormalizeNickname(string? nickname, string openid)
    {
        var trimmed = nickname?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            // 昵称后缀取随机串，避免在昵称中暴露 openid 明文片段。
            var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
            return $"微信用户{suffix}";
        }

        if (trimmed.Length > MaxNicknameLength)
            throw new InvalidOperationException("昵称长度超出限制。");

        return trimmed;
    }
}
