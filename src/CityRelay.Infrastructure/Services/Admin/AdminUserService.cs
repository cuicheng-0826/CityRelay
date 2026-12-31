using System.Globalization;
using CityRelay.Application.Admin;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Admin;

/// <summary>
/// 平台后台用户账户管理服务实现。
/// 变更账户状态要求 RBAC_MANAGE 权限；权限不足或操作人不可用时拒绝并写入审计记录。
/// 禁用账户时同时撤销该用户全部未撤销会话；已签发访问令牌由账户状态校验中间件立即拦截。
/// </summary>
public sealed class AdminUserService : IAdminUserService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public AdminUserService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task ChangeUserStatusAsync(
        long operatorUserId,
        long targetUserId,
        UserStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(targetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(targetStatus));
        }

        if (targetStatus is not (UserStatus.Disabled or UserStatus.Normal))
        {
            throw new ArgumentException(
                "后台只支持禁用或恢复正常用户账户。");
        }

        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.RbacManage,
            cancellationToken);

        if (!authorized)
        {
            await _auditLogWriter.WriteAsync(
                new AuditLogEntry
                {
                    ActorUserId = operatorUserId,
                    ActorType = AuditOperatorType.NormalUser,
                    ModuleCode = AuditLogCodes.Modules.Rbac,
                    ActionCode = AuditLogCodes.Actions.AccessDenied,
                    ResourceType = AuditLogCodes.ResourceTypes.User,
                    ResourceId = targetUserId.ToString(CultureInfo.InvariantCulture),
                    ActionResult = AuditActionResult.Failure,
                    ActionSummary = "无权变更用户账户状态（缺少 RBAC_MANAGE 权限），已拒绝。"
                },
                cancellationToken);

            throw new UnauthorizedAccessException("无权变更用户账户状态。");
        }

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(x => x.Id == targetUserId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("用户不存在。");
        }

        if (user.UserStatus == UserStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "已注销用户不能变更状态。");
        }

        if (targetStatus == UserStatus.Disabled && targetUserId == operatorUserId)
        {
            throw new InvalidOperationException(
                "不能禁用当前登录的账户。");
        }

        // 目标状态与当前状态一致时视为幂等成功，不刷新更新时间、不重复写审计。
        if (user.UserStatus == targetStatus)
        {
            return;
        }

        _dbContext.Entry(user)
            .Property(x => x.RowVersion)
            .OriginalValue = rowVersion;

        var now = DateTime.UtcNow;

        user.UserStatus = targetStatus;
        user.UpdatedAt = now;

        if (targetStatus == UserStatus.Disabled)
        {
            // 禁用后撤销全部未撤销会话，刷新令牌一律失败。
            var activeSessions = await _dbContext.UserSessions
                .Where(x => x.UserId == targetUserId && x.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var session in activeSessions)
            {
                session.RevokedAt = now;
            }
        }

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Rbac,
                ActionCode = AuditLogCodes.Actions.UserStatusChange,
                ResourceType = AuditLogCodes.ResourceTypes.User,
                ResourceId = user.UserNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = targetStatus == UserStatus.Disabled
                    ? $"后台禁用用户账户 {user.UserNo}。"
                    : $"后台恢复用户账户 {user.UserNo} 为正常状态。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
