using System.Data;
using CityRelay.Application.Auth;
using CityRelay.Domain.Entities.Users;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using CityRelay.Domain.Enums;

namespace CityRelay.Infrastructure.Services.Auth;

/// <summary>
/// 用户与身份认证服务实现（DB01）。
/// </summary>
public sealed class AuthService : IAuthService
{
    private const int MinPasswordLength = 6;
    private const int MaxPasswordLength = 64;

    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _crypto;
    private readonly SecurityOptions _options;

    public AuthService(
        CityRelayDbContext dbContext,
        SecurityCryptoService crypto,
        IOptions<SecurityOptions> options)
    {
        _dbContext = dbContext;
        _crypto = crypto;
        _options = options.Value;
    }

    public async Task<AuthTokenResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ProviderCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ProviderAppScope);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.IdentityValue);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Nickname);

        var password = ValidatePassword(request.Password);

        var providerCode = request.ProviderCode.Trim().ToUpperInvariant();
        var scope = request.ProviderAppScope.Trim();
        var identityHash = _crypto.ComputeIdentityHmac(request.IdentityValue);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var exists = await _dbContext.UserIdentities
            .AnyAsync(
                x => x.ProviderCode == providerCode
                     && x.ProviderAppScope == scope
                     && x.IdentityValueHash == identityHash,
                cancellationToken);

        if (exists)
            throw new InvalidOperationException("该登录身份已存在，不能重复注册。");

        var now = DateTime.UtcNow;
        var user = new User
        {
            UserNo = GenerateNo("U"),
            Nickname = request.Nickname.Trim(),
            PasswordHash = PasswordHasher.Hash(password),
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
            ProviderCode = providerCode,
            ProviderAppScope = scope,
            IdentityValueCiphertext = _crypto.EncryptSensitive(request.IdentityValue.Trim()),
            IdentityValueHash = identityHash,
            IsVerified = true,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.UserIdentities.Add(identity);

        var (response, session) = CreateSessionAndTokens(
            user,
            now,
            request.ClientIp,
            request.UserAgent);

        _dbContext.UserSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    public Task<AuthTokenResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        return AuthenticateAsync(request, requireAdminPermission: false, cancellationToken);
    }

    public Task<AuthTokenResponse> AdminLoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        return AuthenticateAsync(request, requireAdminPermission: true, cancellationToken);
    }

    private async Task<AuthTokenResponse> AuthenticateAsync(
        LoginRequest request,
        bool requireAdminPermission,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ProviderCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ProviderAppScope);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.IdentityValue);

        if (string.IsNullOrEmpty(request.Password))
            throw new InvalidOperationException("请输入登录密码。");

        var providerCode = request.ProviderCode.Trim().ToUpperInvariant();
        var scope = request.ProviderAppScope.Trim();
        var identityHash = _crypto.ComputeIdentityHmac(request.IdentityValue);

        var identity = await _dbContext.UserIdentities
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.ProviderCode == providerCode
                     && x.ProviderAppScope == scope
                     && x.IdentityValueHash == identityHash,
                cancellationToken);

        if (identity is null)
            throw new InvalidOperationException("登录身份不存在或凭证无效。");

        // 密码校验：账号未设置密码或密码不匹配时一律拒绝，不区分具体原因。
        if (!PasswordHasher.Verify(request.Password, identity.User.PasswordHash))
            throw new InvalidOperationException("登录账号或密码错误。");

        if (identity.User.UserStatus != UserStatus.Normal)
            throw new InvalidOperationException("当前账户已被禁用或注销，无法登录。");

        if (requireAdminPermission)
        {
            var hasAnyPermission = await PlatformRoleAuthorization.HasAnyPermissionAsync(
                _dbContext,
                identity.User.Id,
                cancellationToken);

            if (!hasAnyPermission)
                throw new UnauthorizedAccessException("当前账号不具备后台管理权限，无法登录后台。");
        }

        var now = DateTime.UtcNow;
        identity.User.LastLoginAt = now;
        identity.User.UpdatedAt = now;

        var (response, session) = CreateSessionAndTokens(
            identity.User,
            now,
            request.ClientIp,
            request.UserAgent);

        _dbContext.UserSessions.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task<AuthTokenResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RefreshToken);
        var tokenHash = _crypto.HashRefreshToken(request.RefreshToken);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var oldSession = await _dbContext.UserSessions
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.RefreshTokenHash == tokenHash,
                cancellationToken);

        if (oldSession is null)
            throw new InvalidOperationException("刷新令牌无效。");

        var now = DateTime.UtcNow;

        if (oldSession.RevokedAt is not null || oldSession.ReplacedBySessionId is not null)
            throw new InvalidOperationException("刷新令牌已失效或已被轮换，禁止重放。");

        if (oldSession.ExpiresAt <= now)
            throw new InvalidOperationException("刷新令牌已过期。");

        if (oldSession.User.UserStatus != UserStatus.Normal)
            throw new InvalidOperationException("当前账户已被禁用或注销，无法刷新令牌。");

        var (response, newSession) = CreateSessionAndTokens(
            oldSession.User,
            now,
            request.ClientIp,
            request.UserAgent);

        _dbContext.UserSessions.Add(newSession);
        await _dbContext.SaveChangesAsync(cancellationToken);

        oldSession.RevokedAt = now;
        oldSession.LastUsedAt = now;
        oldSession.ReplacedBySessionId = newSession.Id;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    public async Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        if (request.RevokeAllSessions)
        {
            var activeSessions = await _dbContext.UserSessions
                .Where(x => x.UserId == request.UserId && x.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var session in activeSessions)
            {
                session.RevokedAt = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            throw new ArgumentException("单会话退出必须提供 RefreshToken。");

        var tokenHash = _crypto.HashRefreshToken(request.RefreshToken);
        var target = await _dbContext.UserSessions
            .SingleOrDefaultAsync(
                x => x.UserId == request.UserId && x.RefreshTokenHash == tokenHash,
                cancellationToken);

        if (target is not null && target.RevokedAt is null)
        {
            target.RevokedAt = now;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private (AuthTokenResponse Response, UserSession Session) CreateSessionAndTokens(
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

    private static string GenerateNo(string prefix)
    {
        return $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    /// <summary>
    /// 校验注册密码：非空且长度在 6 至 64 个字符之间。
    /// 校验失败抛出 <see cref="InvalidOperationException"/>（控制器映射为 400）。
    /// </summary>
    private static string ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("密码不能为空。");

        if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
            throw new InvalidOperationException(
                $"密码长度需为 {MinPasswordLength} 至 {MaxPasswordLength} 个字符。");

        return password;
    }
}
