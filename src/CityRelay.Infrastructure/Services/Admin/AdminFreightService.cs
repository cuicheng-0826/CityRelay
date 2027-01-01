using System.Globalization;
using CityRelay.Application.Admin;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Admin;

/// <summary>
/// 平台后台货源状态管理服务实现。
/// 仅支持上架（含从暂停恢复）与下架；要求操作人账户正常且同时具备
/// PLATFORM_ADMIN 角色与 FREIGHT_AUDIT 权限，否则写入失败审计并拒绝。
/// </summary>
public sealed class AdminFreightService : IAdminFreightService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public AdminFreightService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task ChangeStatusAsync(
        long operatorUserId,
        long freightId,
        FreightStatus targetStatus,
        byte[] rowVersion,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(targetStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(targetStatus));
        }

        if (targetStatus is not (FreightStatus.Recruiting or FreightStatus.Offline))
        {
            throw new InvalidOperationException("后台仅支持上架与下架操作。");
        }

        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var hasPermission = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.FreightAudit,
            cancellationToken);
        var isAdmin = await PlatformRoleAuthorization.IsPlatformAdminAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        if (!hasPermission || !isAdmin)
        {
            await _auditLogWriter.WriteAsync(
                new AuditLogEntry
                {
                    ActorUserId = operatorUserId,
                    ActorType = AuditOperatorType.NormalUser,
                    ModuleCode = AuditLogCodes.Modules.Freight,
                    ActionCode = AuditLogCodes.Actions.AccessDenied,
                    ResourceType = AuditLogCodes.ResourceTypes.Freight,
                    ResourceId = freightId.ToString(CultureInfo.InvariantCulture),
                    ActionResult = AuditActionResult.Failure,
                    ActionSummary = "无权变更货源状态（需要平台管理员角色与 FREIGHT_AUDIT 权限），已拒绝。"
                },
                cancellationToken);

            throw new UnauthorizedAccessException("无权变更货源状态。");
        }

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(x => x.Id == freightId, cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在。");
        }

        // 目标状态与当前状态一致时幂等返回，不刷新更新时间、不重复写审计与上架历史。
        if (freight.FreightStatus == targetStatus)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var isPublishing = false;
        var isResuming = false;

        switch (targetStatus)
        {
            case FreightStatus.Recruiting:
                if (freight.FreightStatus == FreightStatus.Paused)
                {
                    // 暂停后恢复，不改变审核状态与发布时间，不新增上架历史。
                    isResuming = true;
                    break;
                }

                if (freight.FreightStatus is not (FreightStatus.Draft
                    or FreightStatus.Offline
                    or FreightStatus.PendingAudit))
                {
                    throw new InvalidOperationException(
                        "当前货源状态不允许上架或恢复。");
                }

                if (freight.ExpiresAt.HasValue && freight.ExpiresAt.Value <= now)
                {
                    throw new InvalidOperationException(
                        "货源已过期，不能上架。");
                }

                if (freight.VisibilityType == FreightVisibilityType.AssignedDriversOnly)
                {
                    var hasTarget = await _dbContext.FreightTargets
                        .AnyAsync(
                            x => x.FreightId == freightId,
                            cancellationToken);

                    if (!hasTarget)
                    {
                        throw new InvalidOperationException(
                            "指定司机可见的货源必须至少指定一位司机。");
                    }
                }

                isPublishing = true;
                break;

            case FreightStatus.Offline:
                if (freight.FreightStatus is not (FreightStatus.Draft
                    or FreightStatus.PendingAudit
                    or FreightStatus.Recruiting
                    or FreightStatus.Paused))
                {
                    throw new InvalidOperationException(
                        "当前货源状态不允许下架。");
                }

                break;

            default:
                throw new InvalidOperationException(
                    "后台仅支持上架与下架操作。");
        }

        _dbContext.Entry(freight)
            .Property(x => x.RowVersion)
            .OriginalValue = rowVersion;

        freight.FreightStatus = targetStatus;
        freight.UpdatedAt = now;

        if (isPublishing)
        {
            // 平台管理员上架与发布人自行上架业务口径一致：
            // 审核状态视为通过，首次上架写入发布时间，并记录一条上架历史。
            var previousAuditStatus = freight.AuditStatus;

            freight.AuditStatus = FreightAuditStatus.Approved;
            freight.PublishedAt ??= now;

            _dbContext.FreightAuditRecords.Add(
                new FreightAuditRecord
                {
                    AuditRecordNo = GenerateAuditRecordNo(),
                    FreightId = freight.Id,
                    FreightVersion = freight.FreightVersion,
                    AuditAction = AuditActionType.Approved,
                    PreviousAuditStatus = previousAuditStatus,
                    CurrentAuditStatus = FreightAuditStatus.Approved,
                    AuditRemark = "后台管理员上架。",
                    OperatorUserId = operatorUserId,
                    OperatorType = AuditOperatorType.PlatformAdmin,
                    CreatedAt = now
                });
        }

        var actionSummary = targetStatus == FreightStatus.Offline
            ? $"后台管理员下架货源 {freight.FreightNo}。"
            : isResuming
                ? $"后台管理员恢复上架货源 {freight.FreightNo}。"
                : $"后台管理员上架货源 {freight.FreightNo}。";

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Freight,
                ActionCode = AuditLogCodes.Actions.FreightStatusChange,
                ResourceType = AuditLogCodes.ResourceTypes.Freight,
                ResourceId = freight.FreightNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = actionSummary
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateAuditRecordNo()
    {
        return $"FAR{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }
}
