using CityRelay.Application.Configs;
using CityRelay.Application.Configs.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Configs;

/// <summary>
/// 系统配置管理服务实现（DB13）。
/// </summary>
/// <remarks>
/// 创建、修改与查询均要求操作人持有 SYSTEM_CONFIG_MANAGE 权限；
/// 默认仅平台管理员拥有该权限。
/// 秘密凭据一律拒绝写入，创建与修改结果写入 AuditLogs。
/// </remarks>
public sealed class SystemConfigurationService : ISystemConfigurationService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly AuditLogWriter _auditLogWriter;

    public SystemConfigurationService(
        CityRelayDbContext dbContext,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _auditLogWriter = auditLogWriter;
    }

    public async Task<SystemConfigurationDto> CreateAsync(
        long operatorUserId,
        CreateSystemConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureAdministratorAsync(
            operatorUserId,
            AuditLogCodes.Actions.ConfigCreate,
            cancellationToken);

        var key = SystemConfigurationRules.NormalizeConfigKey(request.ConfigKey);
        var group = SystemConfigurationRules.NormalizeConfigGroup(request.ConfigGroup);
        var value = SystemConfigurationRules.NormalizeConfigValue(request.ConfigValue);
        var description = SystemConfigurationRules.NormalizeConfigDescription(
            request.ConfigDescription);

        if (SystemConfigurationRules.LooksLikeSecret(key, value))
        {
            await RecordFailureAsync(
                operatorUserId,
                AuditLogCodes.Actions.ConfigCreate,
                null,
                "创建系统配置被拒绝：疑似秘密凭据。",
                cancellationToken);

            throw new InvalidOperationException(
                SystemConfigurationRules.SecretNotAllowedMessage);
        }

        var exists = await _dbContext.SystemConfigurations
            .AsNoTracking()
            .AnyAsync(x => x.ConfigKey == key, cancellationToken);

        if (exists)
        {
            await RecordFailureAsync(
                operatorUserId,
                AuditLogCodes.Actions.ConfigCreate,
                key,
                $"创建系统配置 {key} 被拒绝：配置键已存在。",
                cancellationToken);

            throw new InvalidOperationException("配置键已存在。");
        }

        var now = DateTime.UtcNow;

        var entity = new SystemConfiguration
        {
            ConfigKey = key,
            ConfigValue = value,
            ConfigGroup = group,
            ConfigDescription = description,
            IsEnabled = request.IsEnabled,
            CreatedAt = now,
            UpdatedAt = now,
            UpdatedByUserId = operatorUserId
        };

        _dbContext.SystemConfigurations.Add(entity);

        var auditLog = _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.SystemConfig,
                ActionCode = AuditLogCodes.Actions.ConfigCreate,
                ResourceType = AuditLogCodes.ResourceTypes.SystemConfig,
                ResourceId = key,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"创建系统配置 {key}。"
            });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        when (IsUniqueConstraintViolation(ex))
        {
            _dbContext.Entry(entity).State = EntityState.Detached;
            _dbContext.Entry(auditLog).State = EntityState.Detached;

            throw new InvalidOperationException("配置键已存在。");
        }

        return MapToDto(entity);
    }

    public async Task<SystemConfigurationDto> UpdateAsync(
        long operatorUserId,
        long configurationId,
        UpdateSystemConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await EnsureAdministratorAsync(
            operatorUserId,
            AuditLogCodes.Actions.ConfigUpdate,
            cancellationToken);

        if (request.RowVersion is null || request.RowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion 不能为空。");
        }

        var entity = await _dbContext.SystemConfigurations
            .SingleOrDefaultAsync(x => x.Id == configurationId, cancellationToken);

        if (entity is null)
        {
            throw new KeyNotFoundException("系统配置不存在。");
        }

        var group = SystemConfigurationRules.NormalizeConfigGroup(request.ConfigGroup);
        var value = SystemConfigurationRules.NormalizeConfigValue(request.ConfigValue);
        var description = SystemConfigurationRules.NormalizeConfigDescription(
            request.ConfigDescription);

        if (SystemConfigurationRules.LooksLikeSecret(entity.ConfigKey, value))
        {
            await RecordFailureAsync(
                operatorUserId,
                AuditLogCodes.Actions.ConfigUpdate,
                entity.ConfigKey,
                $"修改系统配置 {entity.ConfigKey} 被拒绝：疑似秘密凭据。",
                cancellationToken);

            throw new InvalidOperationException(
                SystemConfigurationRules.SecretNotAllowedMessage);
        }

        // 将客户端读取到的版本作为并发检查基准。
        _dbContext.Entry(entity)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        entity.ConfigGroup = group;
        entity.ConfigValue = value;
        entity.ConfigDescription = description;
        entity.IsEnabled = request.IsEnabled;
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedByUserId = operatorUserId;

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.SystemConfig,
                ActionCode = AuditLogCodes.Actions.ConfigUpdate,
                ResourceType = AuditLogCodes.ResourceTypes.SystemConfig,
                ResourceId = entity.ConfigKey,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"修改系统配置 {entity.ConfigKey}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapToDto(entity);
    }

    public async Task<SystemConfigurationDto> GetAsync(
        long operatorUserId,
        long configurationId,
        CancellationToken cancellationToken = default)
    {
        await EnsureBackendReaderAsync(operatorUserId, cancellationToken);

        var entity = await _dbContext.SystemConfigurations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == configurationId, cancellationToken);

        if (entity is null)
        {
            throw new KeyNotFoundException("系统配置不存在。");
        }

        return MapToDto(entity);
    }

    public async Task<SystemConfigurationPageDto> GetListAsync(
        long operatorUserId,
        SystemConfigurationQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "页码必须大于等于 1。");
        }

        if (request.PageSize < 1 || request.PageSize > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "每页数量必须在 1 到 100 之间。");
        }

        await EnsureBackendReaderAsync(operatorUserId, cancellationToken);

        var query = _dbContext.SystemConfigurations.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.ConfigGroup))
        {
            var group = request.ConfigGroup.Trim();
            query = query.Where(x => x.ConfigGroup == group);
        }

        if (request.IsEnabled.HasValue)
        {
            query = query.Where(x => x.IsEnabled == request.IsEnabled.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var keyword = request.Keyword.Trim();
            query = query.Where(
                x => x.ConfigKey.Contains(keyword) ||
                     (x.ConfigDescription != null &&
                      x.ConfigDescription.Contains(keyword)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.ConfigKey)
            .ThenBy(x => x.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new SystemConfigurationDto
            {
                Id = x.Id,
                ConfigKey = x.ConfigKey,
                ConfigValue = x.ConfigValue,
                ConfigGroup = x.ConfigGroup,
                ConfigDescription = x.ConfigDescription,
                IsEnabled = x.IsEnabled,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                UpdatedByUserId = x.UpdatedByUserId,
                RowVersion = x.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new SystemConfigurationPageDto
        {
            Items = items,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }

    private async Task EnsureAdministratorAsync(
        long operatorUserId,
        string actionCode,
        CancellationToken cancellationToken)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var isAdmin = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.SystemConfigManage,
            cancellationToken);

        if (!isAdmin)
        {
            await RecordFailureAsync(
                operatorUserId,
                actionCode,
                null,
                "系统配置写操作被拒绝：缺少 SYSTEM_CONFIG_MANAGE 权限。",
                cancellationToken);

            throw new UnauthorizedAccessException("无权管理系统配置。");
        }
    }

    private async Task EnsureBackendReaderAsync(
        long operatorUserId,
        CancellationToken cancellationToken)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            operatorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            operatorUserId,
            PlatformPermissionCodes.SystemConfigManage,
            cancellationToken);

        if (!authorized)
        {
            throw new UnauthorizedAccessException("无权查看系统配置。");
        }
    }

    private async Task RecordFailureAsync(
        long operatorUserId,
        string actionCode,
        string? resourceId,
        string summary,
        CancellationToken cancellationToken)
    {
        await _auditLogWriter.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.SystemConfig,
                ActionCode = actionCode,
                ResourceType = AuditLogCodes.ResourceTypes.SystemConfig,
                ResourceId = resourceId,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = summary
            },
            cancellationToken);
    }

    private static SystemConfigurationDto MapToDto(SystemConfiguration entity)
    {
        return new SystemConfigurationDto
        {
            Id = entity.Id,
            ConfigKey = entity.ConfigKey,
            ConfigValue = entity.ConfigValue,
            ConfigGroup = entity.ConfigGroup,
            ConfigDescription = entity.ConfigDescription,
            IsEnabled = entity.IsEnabled,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            UpdatedByUserId = entity.UpdatedByUserId,
            RowVersion = entity.RowVersion
        };
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
               && sqlException.Number is 2601 or 2627;
    }
}
