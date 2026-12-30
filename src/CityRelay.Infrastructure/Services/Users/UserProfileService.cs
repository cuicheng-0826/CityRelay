using System.Data;
using CityRelay.Application.Users;
using CityRelay.Application.Users.Models;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Users;

/// <summary>
/// 用户资料与登录身份管理服务实现（DB01）。
/// </summary>
public sealed class UserProfileService : IUserProfileService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly SecurityCryptoService _crypto;

    public UserProfileService(
        CityRelayDbContext dbContext,
        SecurityCryptoService crypto)
    {
        _dbContext = dbContext;
        _crypto = crypto;
    }

    public async Task<UserProfileDto?> GetProfileAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new UserProfileDto(
                x.Id,
                x.UserNo,
                x.Nickname,
                x.AvatarFileId,
                x.UserStatus,
                x.CreatedAt,
                x.LastLoginAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        long userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus == UserStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销账户不能修改资料。");
        }

        if (request.Nickname is not null)
        {
            var nickname = request.Nickname.Trim();

            if (nickname.Length == 0)
            {
                throw new ArgumentException("昵称不能为空。");
            }

            if (nickname.Length > 50)
            {
                throw new ArgumentException("昵称长度不能超过 50 个字符。");
            }

            user.Nickname = nickname;
        }

        if (request.RemoveAvatar)
        {
            user.AvatarFileId = null;
        }
        else if (request.AvatarFileId.HasValue)
        {
            var avatarFileId = request.AvatarFileId.Value;

            var owned = await _dbContext.FileRecords
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == avatarFileId
                         && x.UploadedByUserId == userId
                         && x.FileCategory == FileCategory.UserAvatar
                         && x.FileStatus == FileStatus.Active,
                    cancellationToken);

            if (!owned)
            {
                throw new InvalidOperationException(
                    "头像文件不存在、归属不匹配或不可用。");
            }

            user.AvatarFileId = avatarFileId;
        }

        user.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UserProfileDto(
            user.Id,
            user.UserNo,
            user.Nickname,
            user.AvatarFileId,
            user.UserStatus,
            user.CreatedAt,
            user.LastLoginAt);
    }

    public async Task<UserIdentityDto> BindIdentityAsync(
        long userId,
        BindIdentityRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ArgumentException.ThrowIfNullOrWhiteSpace(request.ProviderCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ProviderAppScope);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.IdentityValue);

        var providerCode = request.ProviderCode.Trim().ToUpperInvariant();
        var scope = request.ProviderAppScope.Trim();

        if (providerCode.Length > 32)
        {
            throw new ArgumentException("身份提供方编码长度不能超过 32 个字符。");
        }

        if (scope.Length > 64)
        {
            throw new ArgumentException("身份应用范围长度不能超过 64 个字符。");
        }

        var identityHash = _crypto.ComputeIdentityHmac(request.IdentityValue);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus == UserStatus.Cancelled)
        {
            throw new InvalidOperationException("已注销账户不能绑定登录身份。");
        }

        var exists = await _dbContext.UserIdentities
            .AnyAsync(
                x => x.ProviderCode == providerCode
                     && x.ProviderAppScope == scope
                     && x.IdentityValueHash == identityHash,
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "该登录身份已被绑定，不能重复绑定。");
        }

        var now = DateTime.UtcNow;

        var identity = new UserIdentity
        {
            UserId = userId,
            ProviderCode = providerCode,
            ProviderAppScope = scope,
            IdentityValueCiphertext =
                _crypto.EncryptSensitive(request.IdentityValue.Trim()),
            IdentityValueHash = identityHash,
            IsVerified = true,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.UserIdentities.Add(identity);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // UQ_UserIdentities_ProviderScopeHash 唯一约束兜底并发写入。
            throw new InvalidOperationException(
                "该登录身份已被绑定，不能重复绑定。");
        }

        await transaction.CommitAsync(cancellationToken);

        return new UserIdentityDto(
            identity.Id,
            identity.ProviderCode,
            identity.ProviderAppScope,
            identity.IsVerified,
            identity.VerifiedAt,
            identity.CreatedAt);
    }

    public async Task UnbindIdentityAsync(
        long userId,
        long identityId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var identity = await _dbContext.UserIdentities
            .SingleOrDefaultAsync(
                x => x.Id == identityId && x.UserId == userId,
                cancellationToken);

        if (identity is null)
        {
            throw new KeyNotFoundException("登录身份不存在或无权操作。");
        }

        var identityCount = await _dbContext.UserIdentities
            .CountAsync(x => x.UserId == userId, cancellationToken);

        if (identityCount <= 1)
        {
            throw new InvalidOperationException(
                "至少需要保留一个可用的登录身份。");
        }

        _dbContext.UserIdentities.Remove(identity);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserIdentityDto>> GetIdentitiesAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserIdentities
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderBy(x => x.Id)
            .Select(x => new UserIdentityDto(
                x.Id,
                x.ProviderCode,
                x.ProviderAppScope,
                x.IsVerified,
                x.VerifiedAt,
                x.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task DeactivateAccountAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus == UserStatus.Cancelled)
        {
            throw new InvalidOperationException("账户已经注销。");
        }

        var now = DateTime.UtcNow;

        user.UserStatus = UserStatus.Cancelled;
        user.UpdatedAt = now;

        // 注销后立即撤销全部会话，后续刷新请求一律失败。
        var activeSessions = await _dbContext.UserSessions
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.RevokedAt = now;
        }

        // 登录身份绑定必须保留：
        // 若随注销一并删除，同一身份即可被再次注册为新账户，
        // 违反“不能通过更换登录身份创建重复账户”的业务约束。
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
