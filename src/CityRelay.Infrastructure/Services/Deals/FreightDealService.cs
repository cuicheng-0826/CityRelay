using CityRelay.Application.Deals;
using CityRelay.Application.Deals.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Configs;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CityRelay.Infrastructure.Services.Deals;

/// <summary>
/// 撮合成交记录服务（DB08）。
/// 提供解除申请、解除审核、管理员取消与查询能力。
/// 人工审核开关（DEAL_CLOSE_MANUAL_AUDIT_ENABLED）未启用时（默认状态），
/// 申请解除后免人工审核自动确认解除。
/// </summary>
public sealed class FreightDealService : IFreightDealService
{
    /// <summary>
    /// 人工审核未启用时自动确认解除的固定备注。
    /// </summary>
    public const string AutoApproveRemark = "无需人工审核，系统自动通过";

    private readonly CityRelayDbContext _dbContext;
    private readonly FreightDealWriter _recordWriter;
    private readonly AuditLogWriter _auditLogWriter;
    private readonly SystemConfigurationReader _configurationReader;

    public FreightDealService(
        CityRelayDbContext dbContext,
        FreightDealWriter recordWriter,
        AuditLogWriter auditLogWriter,
        SystemConfigurationReader configurationReader)
    {
        _dbContext = dbContext;
        _recordWriter = recordWriter;
        _auditLogWriter = auditLogWriter;
        _configurationReader = configurationReader;
    }

    /// <summary>
    /// 查询成交详情。
    /// </summary>
    public async Task<FreightDealDto> GetAsync(
        long requesterUserId,
        long dealId,
        CancellationToken cancellationToken = default)
    {
        var deal = await _dbContext.FreightDeals
            .AsNoTracking()
            .Where(x => x.Id == dealId)
            .SingleOrDefaultAsync(cancellationToken);

        if (deal is null)
        {
            throw new KeyNotFoundException("成交记录不存在。");
        }

        var driverUserId =
            await ResolveDriverUserIdAsync(deal.DriverId, cancellationToken);

        if (!FreightDealRules.IsDealParty(
                requesterUserId,
                deal.PublisherUserId,
                driverUserId))
        {
            throw new InvalidOperationException(
                "只有成交当事人可以查看成交记录。");
        }

        return MapToDto(deal);
    }

    /// <summary>
    /// 按货源查询成交记录。
    /// 发布人可查看该货源成交记录，司机仅可查看本人的成交记录。
    /// </summary>
    public async Task<IReadOnlyList<FreightDealDto>> GetByFreightAsync(
        long requesterUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var freight = await _dbContext.Freights
            .AsNoTracking()
            .Where(x => x.Id == freightId)
            .Select(x => new
            {
                x.Id,
                x.PublisherUserId
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在。");
        }

        var deals = await _dbContext.FreightDeals
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        if (deals.Count == 0)
        {
            return [];
        }

        if (freight.PublisherUserId == requesterUserId)
        {
            return deals.Select(MapToDto).ToList();
        }

        // 非发布人仅可查看本人作为成交司机的记录（包含历史已注销司机档案）。
        var driverIds = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == requesterUserId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (driverIds.Count == 0)
        {
            return [];
        }

        return deals
            .Where(x => driverIds.Contains(x.DriverId))
            .Select(MapToDto)
            .ToList();
    }

    /// <summary>
    /// 查询成交历史记录，按序号升序返回。
    /// </summary>
    public async Task<IReadOnlyList<FreightDealRecordDto>> GetRecordsAsync(
        long requesterUserId,
        long dealId,
        CancellationToken cancellationToken = default)
    {
        var deal = await _dbContext.FreightDeals
            .AsNoTracking()
            .Where(x => x.Id == dealId)
            .Select(x => new
            {
                x.Id,
                x.PublisherUserId,
                x.DriverId
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (deal is null)
        {
            throw new KeyNotFoundException("成交记录不存在。");
        }

        var driverUserId =
            await ResolveDriverUserIdAsync(deal.DriverId, cancellationToken);

        if (!FreightDealRules.IsDealParty(
                requesterUserId,
                deal.PublisherUserId,
                driverUserId))
        {
            throw new InvalidOperationException(
                "只有成交当事人可以查看成交历史。");
        }

        var records = await _dbContext.FreightDealRecords
            .AsNoTracking()
            .Where(x => x.DealId == dealId)
            .OrderBy(x => x.SequenceNumber)
            .ToListAsync(cancellationToken);

        return records.Select(MapRecordToDto).ToList();
    }

    /// <summary>
    /// 货源发布人或成交司机申请解除成交。
    /// </summary>
    public async Task<FreightDealDto> RequestCloseAsync(
        long requesterUserId,
        long dealId,
        RequestDealCloseRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reason = FreightDealRules.ValidateReason(
            request.Reason,
            "申请解除");

        var remark = FreightDealRules.ValidateRemark(request.Remark);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var deal = await LoadDealForUpdateAsync(dealId, cancellationToken);

        var driverUserId =
            await ResolveDriverUserIdAsync(deal.DriverId, cancellationToken);

        if (!FreightDealRules.IsDealParty(
                requesterUserId,
                deal.PublisherUserId,
                driverUserId))
        {
            throw new InvalidOperationException(
                "只有成交当事人可以申请解除成交。");
        }

        if (!FreightDealRules.CanExecute(
                deal.DealStatus,
                FreightDealRules.FreightDealAction.RequestClose))
        {
            throw new InvalidOperationException(
                "当前成交状态不允许申请解除。");
        }

        // 同一用户既为发布人又为司机时按发布人记录。
        var operatorType = requesterUserId == deal.PublisherUserId
            ? OperatorType.Shipper
            : OperatorType.Driver;

        var now = DateTime.UtcNow;
        var previousStatus = deal.DealStatus;
        var manualAuditEnabled =
            await _configurationReader.IsDealCloseManualAuditEnabledAsync(
                cancellationToken);

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                dealId,
                cancellationToken);

        _recordWriter.Write(
            dealId,
            sequenceNumber,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.RequestClose),
            previousStatus,
            FreightDealStatus.CancellationPending,
            requesterUserId,
            operatorType,
            reason,
            remark,
            now);

        if (manualAuditEnabled)
        {
            deal.DealStatus = FreightDealStatus.CancellationPending;
            deal.CloseRequestedByUserId = requesterUserId;
            deal.CloseRequestedAt = now;
            deal.CloseRequestReason = reason;
            deal.UpdatedAt = now;
        }
        else
        {
            // 人工审核未启用（默认状态）：申请解除与自动确认解除在同一事务内完成，
            // 不进入解除处理中状态；历史保留申请与系统自动确认两条记录。
            deal.DealStatus = FreightDealStatus.Cancelled;
            deal.CloseRequestedByUserId = null;
            deal.CloseRequestedAt = null;
            deal.CloseRequestReason = null;
            deal.ClosedAt = now;
            deal.ClosedByUserId = requesterUserId;
            deal.CloseReason = reason;
            deal.UpdatedAt = now;

            _recordWriter.Write(
                dealId,
                sequenceNumber + 1,
                FreightDealRules.GetActionType(
                    FreightDealRules.FreightDealAction.ConfirmClose),
                FreightDealStatus.CancellationPending,
                FreightDealStatus.Cancelled,
                null,
                OperatorType.System,
                reason,
                AutoApproveRemark,
                now);
        }

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = requesterUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealCloseRequest,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = deal.DealNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"申请解除成交记录 {deal.DealNo}。"
            });

        if (!manualAuditEnabled)
        {
            _auditLogWriter.Add(
                new AuditLogEntry
                {
                    ActorUserId = null,
                    ActorType = AuditOperatorType.System,
                    ModuleCode = AuditLogCodes.Modules.Deal,
                    ActionCode = AuditLogCodes.Actions.DealCloseConfirm,
                    ResourceType = AuditLogCodes.ResourceTypes.Deal,
                    ResourceId = deal.DealNo,
                    ActionResult = AuditActionResult.Success,
                    ActionSummary = $"解除申请无需人工审核，系统自动确认解除成交记录 {deal.DealNo}。"
                });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(deal);
    }

    /// <summary>
    /// 平台后台管理员确认解除成交。
    /// </summary>
    public async Task<FreightDealDto> ConfirmCloseAsync(
        long adminUserId,
        long dealId,
        ConfirmDealCloseRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reason = FreightDealRules.ValidateReason(
            request.Reason,
            "确认解除");

        var remark = FreightDealRules.ValidateRemark(request.Remark);

        await EnsureAdministratorValidAsync(
            adminUserId,
            "确认解除成交",
            cancellationToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var deal = await LoadDealForUpdateAsync(dealId, cancellationToken);

        if (!FreightDealRules.CanExecute(
                deal.DealStatus,
                FreightDealRules.FreightDealAction.ConfirmClose))
        {
            throw new InvalidOperationException(
                "当前成交状态不允许确认解除。");
        }

        var now = DateTime.UtcNow;
        var previousStatus = deal.DealStatus;

        deal.DealStatus = FreightDealRules.GetTargetStatus(
            FreightDealRules.FreightDealAction.ConfirmClose);
        deal.ClosedAt = now;
        deal.ClosedByUserId = adminUserId;
        deal.CloseReason = reason;

        // 状态 3 要求解除申请字段为空，与 CK_FreightDeals_CloseFields 一致。
        deal.CloseRequestedByUserId = null;
        deal.CloseRequestedAt = null;
        deal.CloseRequestReason = null;
        deal.UpdatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                dealId,
                cancellationToken);

        _recordWriter.Write(
            dealId,
            sequenceNumber,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.ConfirmClose),
            previousStatus,
            deal.DealStatus,
            adminUserId,
            OperatorType.PlatformAdmin,
            reason,
            remark,
            now);

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = adminUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealCloseConfirm,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = deal.DealNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"确认解除成交记录 {deal.DealNo}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(deal);
    }

    /// <summary>
    /// 平台后台管理员拒绝解除成交。
    /// </summary>
    public async Task<FreightDealDto> RejectCloseAsync(
        long adminUserId,
        long dealId,
        RejectDealCloseRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reason = FreightDealRules.ValidateReason(
            request.Reason,
            "拒绝解除");

        var remark = FreightDealRules.ValidateRemark(request.Remark);

        await EnsureAdministratorValidAsync(
            adminUserId,
            "拒绝解除成交",
            cancellationToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var deal = await LoadDealForUpdateAsync(dealId, cancellationToken);

        if (!FreightDealRules.CanExecute(
                deal.DealStatus,
                FreightDealRules.FreightDealAction.RejectClose))
        {
            throw new InvalidOperationException(
                "当前成交状态不允许拒绝解除。");
        }

        var now = DateTime.UtcNow;
        var previousStatus = deal.DealStatus;

        deal.DealStatus = FreightDealRules.GetTargetStatus(
            FreightDealRules.FreightDealAction.RejectClose);

        // 回到成交有效状态，当前解除申请字段必须清空；
        // 历史申请与拒绝原因保留在 FreightDealRecords 中。
        deal.CloseRequestedByUserId = null;
        deal.CloseRequestedAt = null;
        deal.CloseRequestReason = null;
        deal.UpdatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                dealId,
                cancellationToken);

        _recordWriter.Write(
            dealId,
            sequenceNumber,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.RejectClose),
            previousStatus,
            deal.DealStatus,
            adminUserId,
            OperatorType.PlatformAdmin,
            reason,
            remark,
            now);

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = adminUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealCloseReject,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = deal.DealNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"拒绝解除成交记录 {deal.DealNo}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(deal);
    }

    /// <summary>
    /// 平台后台管理员取消成交。
    /// </summary>
    public async Task<FreightDealDto> CancelAsync(
        long adminUserId,
        long dealId,
        CancelDealRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reason = FreightDealRules.ValidateReason(
            request.Reason,
            "取消成交");

        var remark = FreightDealRules.ValidateRemark(request.Remark);

        await EnsureAdministratorValidAsync(
            adminUserId,
            "取消成交",
            cancellationToken);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var deal = await LoadDealForUpdateAsync(dealId, cancellationToken);

        if (!FreightDealRules.CanExecute(
                deal.DealStatus,
                FreightDealRules.FreightDealAction.AdminCancel))
        {
            throw new InvalidOperationException(
                "当前成交状态不允许取消。");
        }

        var now = DateTime.UtcNow;
        var previousStatus = deal.DealStatus;

        deal.DealStatus = FreightDealRules.GetTargetStatus(
            FreightDealRules.FreightDealAction.AdminCancel);
        deal.ClosedAt = now;
        deal.ClosedByUserId = adminUserId;
        deal.CloseReason = reason;

        // 状态 4 要求解除申请字段为空，与 CK_FreightDeals_CloseFields 一致。
        deal.CloseRequestedByUserId = null;
        deal.CloseRequestedAt = null;
        deal.CloseRequestReason = null;
        deal.UpdatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                dealId,
                cancellationToken);

        _recordWriter.Write(
            dealId,
            sequenceNumber,
            FreightDealRules.GetActionType(
                FreightDealRules.FreightDealAction.AdminCancel),
            previousStatus,
            deal.DealStatus,
            adminUserId,
            OperatorType.PlatformAdmin,
            reason,
            remark,
            now);

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = adminUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealAdminCancel,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = deal.DealNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"平台后台取消成交记录 {deal.DealNo}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(deal);
    }

    /// <summary>
    /// 查询成交解除人工审核开关状态及待审核数量。
    /// </summary>
    /// <summary>
    /// 查询当前用户的成交列表（作为货主或作为司机参与），按成交时间倒序分页。
    /// </summary>
    public async Task<MyDealPageDto> GetMyDealsAsync(
        long requesterUserId,
        int pageIndex,
        int pageSize,
        FreightDealStatus? dealStatus = null,
        CancellationToken cancellationToken = default)
    {
        if (pageIndex < 1)
        {
            throw new InvalidOperationException("页码必须大于 0。");
        }

        if (pageSize < 1 || pageSize > 50)
        {
            throw new InvalidOperationException("每页数量需在 1 至 50 之间。");
        }

        if (dealStatus.HasValue && !Enum.IsDefined(dealStatus.Value))
        {
            throw new InvalidOperationException("成交状态无效。");
        }

        var driverIds = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == requesterUserId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var baseQuery = _dbContext.FreightDeals.AsNoTracking();

        // 同时作为货主与司机时去重（同一成交只返回一次，货主视角优先）。
        var query = driverIds.Count == 0
            ? baseQuery.Where(x => x.PublisherUserId == requesterUserId)
            : baseQuery.Where(
                x => x.PublisherUserId == requesterUserId || driverIds.Contains(x.DriverId));

        if (dealStatus.HasValue)
        {
            query = query.Where(x => x.DealStatus == dealStatus.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var deals = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = deals
            .Select(x => new MyDealListItemDto
            {
                Id = x.Id,
                DealNo = x.DealNo,
                FreightTitleSnapshot = x.FreightTitleSnapshot,
                OriginCityCodeSnapshot = x.OriginCityCodeSnapshot,
                DestinationCityCodeSnapshot = x.DestinationCityCodeSnapshot,
                DealAmount = x.DealAmount,
                CurrencyCode = x.CurrencyCode,
                DealStatus = x.DealStatus,
                VehiclePlateNumberSnapshot = x.VehiclePlateNumberSnapshot,
                AsShipper = x.PublisherUserId == requesterUserId,
                AcceptedAt = x.AcceptedAt
            })
            .ToList();

        return new MyDealPageDto
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<DealCloseAuditToggleStateDto> GetCloseReviewToggleStateAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdministratorValidAsync(
            operatorUserId,
            "查询成交解除审核开关状态",
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsDealCloseManualAuditEnabledAsync(
                cancellationToken);

        var pendingCount = await _dbContext.FreightDeals
            .AsNoTracking()
            .CountAsync(
                x => x.DealStatus == FreightDealStatus.CancellationPending,
                cancellationToken);

        return new DealCloseAuditToggleStateDto
        {
            ManualAuditEnabled = manualAuditEnabled,
            PendingCount = pendingCount
        };
    }

    /// <summary>
    /// 一键自动确认全部待审核成交解除申请。
    /// 仅当人工审核开关未启用时允许执行。
    /// </summary>
    public async Task<AutoConfirmPendingDealsResultDto> AutoConfirmPendingCloseAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default)
    {
        await EnsureAdministratorValidAsync(
            operatorUserId,
            "一键自动确认待审核解除申请",
            cancellationToken);

        var manualAuditEnabled =
            await _configurationReader.IsDealCloseManualAuditEnabledAsync(
                cancellationToken);

        if (manualAuditEnabled)
        {
            throw new InvalidOperationException(
                "人工审核开关开启时不能批量自动通过。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var pendingStatus = (byte)FreightDealStatus.CancellationPending;

        var pendingDeals = await _dbContext.FreightDeals
            .FromSql(
                $"""
                 SELECT * FROM dbo.FreightDeals WITH (UPDLOCK, ROWLOCK)
                 WHERE DealStatus = {pendingStatus}
                 """)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;

        foreach (var deal in pendingDeals)
        {
            var reason = string.IsNullOrWhiteSpace(deal.CloseRequestReason)
                ? AutoApproveRemark
                : deal.CloseRequestReason.Trim();
            var previousStatus = deal.DealStatus;

            deal.DealStatus = FreightDealStatus.Cancelled;
            deal.CloseRequestedByUserId = null;
            deal.CloseRequestedAt = null;
            deal.CloseRequestReason = null;
            deal.ClosedAt = now;
            deal.ClosedByUserId = operatorUserId;
            deal.CloseReason = reason;
            deal.UpdatedAt = now;

            var sequenceNumber =
                await _recordWriter.AllocateSequenceNumberAsync(
                    deal.Id,
                    cancellationToken);

            _recordWriter.Write(
                deal.Id,
                sequenceNumber,
                FreightDealRules.GetActionType(
                    FreightDealRules.FreightDealAction.ConfirmClose),
                previousStatus,
                FreightDealStatus.Cancelled,
                operatorUserId,
                OperatorType.PlatformAdmin,
                reason,
                AutoApproveRemark,
                now);
        }

        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = operatorUserId,
                ActorType = AuditOperatorType.PlatformAdmin,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealCloseAutoConfirm,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = null,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"人工审核未启用，一键自动确认解除 {pendingDeals.Count} 条待审核成交。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new AutoConfirmPendingDealsResultDto
        {
            ConfirmedCount = pendingDeals.Count
        };
    }

    /// <summary>
    /// 加载成交记录并锁定行。
    /// </summary>
    private async Task<FreightDeal> LoadDealForUpdateAsync(
        long dealId,
        CancellationToken cancellationToken)
    {
        var deal = await _dbContext.FreightDeals
            .FromSql(
                $"""
                 SELECT * FROM dbo.FreightDeals WITH (UPDLOCK, ROWLOCK)
                 WHERE Id = {dealId}
                 """)
            .SingleOrDefaultAsync(cancellationToken);

        if (deal is null)
        {
            throw new KeyNotFoundException("成交记录不存在。");
        }

        return deal;
    }

    /// <summary>
    /// 解析司机档案对应的用户标识。
    /// </summary>
    private async Task<long> ResolveDriverUserIdAsync(
        long driverId,
        CancellationToken cancellationToken)
    {
        var userId = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == driverId)
            .Select(x => (long?)x.UserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (!userId.HasValue)
        {
            throw new InvalidOperationException("成交司机档案不存在。");
        }

        return userId.Value;
    }

    /// <summary>
    /// 校验管理员账户状态与 DEAL_MANAGE 权限。
    /// 权限不足时写入失败审计并拒绝。
    /// </summary>
    private async Task EnsureAdministratorValidAsync(
        long administratorUserId,
        string operationName,
        CancellationToken cancellationToken)
    {
        await PlatformRoleAuthorization.EnsureActiveOperatorAsync(
            _dbContext,
            administratorUserId,
            cancellationToken);

        var authorized = await PlatformRoleAuthorization.HasPermissionAsync(
            _dbContext,
            administratorUserId,
            PlatformPermissionCodes.DealManage,
            cancellationToken);

        if (authorized)
        {
            return;
        }

        await _auditLogWriter.WriteAsync(
            new AuditLogEntry
            {
                ActorUserId = administratorUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.AccessDenied,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ActionResult = AuditActionResult.Failure,
                ActionSummary = $"无权{operationName}（缺少 DEAL_MANAGE 权限），已拒绝。"
            },
            cancellationToken);

        throw new UnauthorizedAccessException("无权执行成交管理操作。");
    }

    /// <summary>
    /// 映射成交实体为 DTO。
    /// </summary>
    private static FreightDealDto MapToDto(FreightDeal deal)
    {
        return new FreightDealDto
        {
            Id = deal.Id,
            DealNo = deal.DealNo,
            FreightId = deal.FreightId,
            QuotationId = deal.QuotationId,
            PublisherUserId = deal.PublisherUserId,
            DriverId = deal.DriverId,
            VehicleId = deal.VehicleId,
            FreightVersion = deal.FreightVersion,
            DealAmount = deal.DealAmount,
            CurrencyCode = deal.CurrencyCode,
            DealStatus = deal.DealStatus,
            DealRemark = deal.DealRemark,
            AcceptedAt = deal.AcceptedAt,
            CloseRequestedByUserId = deal.CloseRequestedByUserId,
            CloseRequestedAt = deal.CloseRequestedAt,
            CloseRequestReason = deal.CloseRequestReason,
            ClosedAt = deal.ClosedAt,
            ClosedByUserId = deal.ClosedByUserId,
            CloseReason = deal.CloseReason,
            FreightTitleSnapshot = deal.FreightTitleSnapshot,
            CargoNameSnapshot = deal.CargoNameSnapshot,
            CargoDescriptionSnapshot = deal.CargoDescriptionSnapshot,
            WeightSnapshot = deal.WeightSnapshot,
            WeightUnitSnapshot = deal.WeightUnitSnapshot,
            VolumeSnapshot = deal.VolumeSnapshot,
            VolumeUnitSnapshot = deal.VolumeUnitSnapshot,
            QuantitySnapshot = deal.QuantitySnapshot,
            QuantityUnitSnapshot = deal.QuantityUnitSnapshot,
            OriginProvinceCodeSnapshot = deal.OriginProvinceCodeSnapshot,
            OriginCityCodeSnapshot = deal.OriginCityCodeSnapshot,
            OriginDistrictCodeSnapshot = deal.OriginDistrictCodeSnapshot,
            OriginAddressCiphertextSnapshot =
                deal.OriginAddressCiphertextSnapshot?.ToArray(),
            DestinationProvinceCodeSnapshot =
                deal.DestinationProvinceCodeSnapshot,
            DestinationCityCodeSnapshot = deal.DestinationCityCodeSnapshot,
            DestinationDistrictCodeSnapshot =
                deal.DestinationDistrictCodeSnapshot,
            DestinationAddressCiphertextSnapshot =
                deal.DestinationAddressCiphertextSnapshot?.ToArray(),
            LoadingTimeTypeSnapshot = deal.LoadingTimeTypeSnapshot,
            LoadingStartAtSnapshot = deal.LoadingStartAtSnapshot,
            LoadingEndAtSnapshot = deal.LoadingEndAtSnapshot,
            RequiredVehicleTypeSnapshot = deal.RequiredVehicleTypeSnapshot,
            VehiclePlateNumberSnapshot = deal.VehiclePlateNumberSnapshot,
            VehicleTypeSnapshot = deal.VehicleTypeSnapshot,
            VehicleLengthSnapshot = deal.VehicleLengthSnapshot,
            VehicleLoadWeightSnapshot = deal.VehicleLoadWeightSnapshot,
            CreatedAt = deal.CreatedAt,
            UpdatedAt = deal.UpdatedAt
        };
    }

    /// <summary>
    /// 映射成交历史实体为 DTO。
    /// </summary>
    private static FreightDealRecordDto MapRecordToDto(
        FreightDealRecord record)
    {
        return new FreightDealRecordDto
        {
            Id = record.Id,
            RecordNo = record.RecordNo,
            DealId = record.DealId,
            SequenceNumber = record.SequenceNumber,
            ActionType = record.ActionType,
            PreviousDealStatus = record.PreviousDealStatus,
            CurrentDealStatus = record.CurrentDealStatus,
            OperatorUserId = record.OperatorUserId,
            OperatorType = record.OperatorType,
            Reason = record.Reason,
            Remark = record.Remark,
            CreatedAt = record.CreatedAt
        };
    }
}
