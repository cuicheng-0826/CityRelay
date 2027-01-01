using CityRelay.Application.Drivers;
using CityRelay.Application.Quotations;
using CityRelay.Application.Quotations.Models;
using CityRelay.Application.Vehicles;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Deals;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Quotations;
using CityRelay.Domain.Enums;
using CityRelay.Domain.Rules;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Deals;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace CityRelay.Infrastructure.Services.Quotations;

/// <summary>
/// 报价与议价管理服务（DB07）。
/// 同时负责接受报价时的成交创建（DB08）。
/// </summary>
public sealed class QuotationManagementService : IQuotationManagementService
{
    private readonly CityRelayDbContext _dbContext;
    private readonly IDriverQualificationService _qualificationService;
    private readonly IDriverVehicleAuthorizationService _authorizationService;
    private readonly QuotationRecordWriter _recordWriter;
    private readonly FreightDealWriter _dealWriter;
    private readonly AuditLogWriter _auditLogWriter;

    public QuotationManagementService(
        CityRelayDbContext dbContext,
        IDriverQualificationService qualificationService,
        IDriverVehicleAuthorizationService authorizationService,
        QuotationRecordWriter recordWriter,
        FreightDealWriter dealWriter,
        AuditLogWriter auditLogWriter)
    {
        _dbContext = dbContext;
        _qualificationService = qualificationService;
        _authorizationService = authorizationService;
        _recordWriter = recordWriter;
        _dealWriter = dealWriter;
        _auditLogWriter = auditLogWriter;
    }

    /// <summary>
    /// 司机提交报价。
    /// </summary>
    public async Task<QuotationDto> SubmitAsync(
        long driverUserId,
        SubmitQuotationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.FreightId <= 0)
        {
            throw new ArgumentException("货源 ID 无效。", nameof(request));
        }

        if (request.VehicleId <= 0)
        {
            throw new ArgumentException("车辆 ID 无效。", nameof(request));
        }

        if (request.QuotationAmount <= 0)
        {
            throw new ArgumentException("报价金额必须大于零。");
        }

        var freight = await LoadQuotableFreightAsync(
            request.FreightId,
            cancellationToken);

        var driver = await LoadQualifiedDriverAsync(
            driverUserId,
            cancellationToken);

        var vehicle = await LoadQuotableVehicleAsync(
            request.VehicleId,
            cancellationToken);

        // 货源可见性校验：指定司机模式下必须在名单内。
        await EnsureFreightVisibleAsync(
            freight,
            driver.Id,
            cancellationToken);

        // 车辆归属与授权校验。
        if (vehicle.OwnerUserId == driverUserId)
        {
            // 本人车辆：司机必须就是车辆所有人，此处已满足。
        }
        else
        {
            var hasAuthorization =
                await _authorizationService.HasActiveAuthorizationAsync(
                    driver.Id,
                    vehicle.Id,
                    null,
                    cancellationToken);

            if (!hasAuthorization)
            {
                throw new InvalidOperationException(
                    "暂无该车辆的有效授权，请联系车主授予该车辆的使用授权后再报价。");
            }
        }

        // 金额与币种校验。
        QuotationRules.ValidateAmount(
            freight.PricingType,
            freight.ExpectedPrice,
            request.QuotationAmount);

        QuotationRules.ValidateCurrency(
            freight.CurrencyCode,
            freight.CurrencyCode);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        // 先锁定货源行并做二次校验：
        // 防止与接受报价（货源转已成交）并发时插入新的有效报价。
        var lockedFreight = await LockFreightForSubmitAsync(
            request.FreightId,
            cancellationToken);

        if (lockedFreight.FreightVersion != freight.FreightVersion)
        {
            throw new InvalidOperationException(
                "货源内容已变更，请刷新后重新报价。");
        }

        var now = DateTime.UtcNow;

        var quotation = new Quotation
        {
            QuotationNo = GenerateQuotationNo(),
            FreightId = freight.Id,
            DriverId = driver.Id,
            VehicleId = vehicle.Id,
            FreightVersion = freight.FreightVersion,
            QuotationAmount = request.QuotationAmount,
            CurrencyCode = freight.CurrencyCode,
            QuotationRemark = request.QuotationRemark,
            QuotationStatus = QuotationStatus.PendingShipperConfirmation,
            NegotiationRound = DomainValidationLimits.MinimumNegotiationRound,
            SubmittedAt = now,
            IsActive = true,
            VehiclePlateNumberSnapshot = vehicle.PlateNumber,
            VehicleTypeSnapshot = vehicle.VehicleType,
            VehicleLengthSnapshot = vehicle.VehicleLength,
            VehicleLoadWeightSnapshot = vehicle.LoadWeight,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Quotations.Add(quotation);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        when (IsUniqueConstraintViolation(ex))
        {
            // 过滤唯一索引 UX_Quotations_Active_Freight_Driver 拦截重复报价。
            throw new InvalidOperationException(
                "该司机已对该货源存在有效报价。");
        }

        // 首条历史的序号为 1。
        // 报价刚创建，不存在并发写入，直接分配序号 1。
        _recordWriter.Write(
            quotation.Id,
            1,
            freight.FreightVersion,
            QuotationActionType.DriverSubmitted,
            null,
            request.QuotationAmount,
            null,
            (byte)QuotationStatus.PendingShipperConfirmation,
            driverUserId,
            OperatorType.Driver,
            request.QuotationRemark,
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 司机修改报价金额。
    /// </summary>
    public async Task<QuotationDto> ModifyAmountAsync(
        long driverUserId,
        long quotationId,
        ModifyQuotationAmountRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.QuotationAmount <= 0)
        {
            throw new ArgumentException("报价金额必须大于零。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByDriver(quotation, driverUserId);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.DriverModifyAmount))
        {
            throw new InvalidOperationException(
                "只有待货主确认状态的报价可以修改金额。");
        }

        var freight = await LoadQuotableFreightAsync(
            quotation.FreightId,
            cancellationToken);

        QuotationRules.ValidateAmount(
            freight.PricingType,
            freight.ExpectedPrice,
            request.QuotationAmount);

        var now = DateTime.UtcNow;
        var previousAmount = quotation.QuotationAmount;
        var previousStatus = quotation.QuotationStatus;

        quotation.QuotationAmount = request.QuotationAmount;
        quotation.UpdatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            sequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverModifyAmount),
            previousAmount,
            request.QuotationAmount,
            (byte)previousStatus,
            (byte)previousStatus,
            driverUserId,
            OperatorType.Driver,
            request.Remark,
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 货主发起议价。
    /// </summary>
    public async Task<QuotationDto> ProposeNegotiationAsync(
        long shipperUserId,
        long quotationId,
        ProposeNegotiationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ProposedAmount <= 0)
        {
            throw new ArgumentException("议价金额必须大于零。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByPublisherAsync(
            quotation,
            shipperUserId,
            cancellationToken);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.ShipperProposeNegotiation))
        {
            throw new InvalidOperationException(
                "只有待货主确认状态的报价可以发起议价。");
        }

        var freight = await LoadQuotableFreightAsync(
            quotation.FreightId,
            cancellationToken);

        QuotationRules.ValidateAmount(
            freight.PricingType,
            freight.ExpectedPrice,
            request.ProposedAmount);

        var now = DateTime.UtcNow;
        var previousStatus = quotation.QuotationStatus;

        // 货主提出议价金额不改写报价金额，
        // 议价金额只存在于历史记录中，等待司机接受。
        ApplyStatusChange(
            quotation,
            QuotationRules.QuotationAction.ShipperProposeNegotiation,
            now);

        quotation.NegotiationRound += 1;
        quotation.LastNegotiatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            sequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.ShipperProposeNegotiation),
            quotation.QuotationAmount,
            request.ProposedAmount,
            (byte)previousStatus,
            (byte)quotation.QuotationStatus,
            shipperUserId,
            OperatorType.Shipper,
            request.Remark,
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 司机提出新的报价金额。
    /// </summary>
    public async Task<QuotationDto> CounterOfferAsync(
        long driverUserId,
        long quotationId,
        CounterOfferRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ProposedAmount <= 0)
        {
            throw new ArgumentException("还价金额必须大于零。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByDriver(quotation, driverUserId);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.DriverCounterOffer))
        {
            throw new InvalidOperationException(
                "只有议价中状态的报价可以提出新金额。");
        }

        var freight = await LoadQuotableFreightAsync(
            quotation.FreightId,
            cancellationToken);

        QuotationRules.ValidateAmount(
            freight.PricingType,
            freight.ExpectedPrice,
            request.ProposedAmount);

        var now = DateTime.UtcNow;
        var previousAmount = quotation.QuotationAmount;
        var previousStatus = quotation.QuotationStatus;

        quotation.QuotationAmount = request.ProposedAmount;

        ApplyStatusChange(
            quotation,
            QuotationRules.QuotationAction.DriverCounterOffer,
            now);

        quotation.NegotiationRound += 1;
        quotation.LastNegotiatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            sequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverCounterOffer),
            previousAmount,
            request.ProposedAmount,
            (byte)previousStatus,
            (byte)quotation.QuotationStatus,
            driverUserId,
            OperatorType.Driver,
            request.Remark,
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 司机接受货主当前提出的议价金额。
    /// </summary>
    public async Task<QuotationDto> AcceptShipperProposalAsync(
        long driverUserId,
        long quotationId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByDriver(quotation, driverUserId);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.DriverAcceptShipperProposal))
        {
            throw new InvalidOperationException(
                "只有议价中状态的报价可以接受货主议价金额。");
        }

        // 读取货主最近一次提出的议价金额。
        var proposal = await _dbContext.QuotationRecords
            .AsNoTracking()
            .Where(x =>
                x.QuotationId == quotationId &&
                x.ActionType ==
                    QuotationActionType.ShipperNegotiationProposed)
            .OrderByDescending(x => x.SequenceNumber)
            .Select(x => (decimal?)x.CurrentAmount)
            .FirstOrDefaultAsync(cancellationToken);

        if (!proposal.HasValue)
        {
            throw new InvalidOperationException(
                "货主尚未提出议价金额，无法接受。");
        }

        var freight = await LoadQuotableFreightAsync(
            quotation.FreightId,
            cancellationToken);

        QuotationRules.ValidateAmount(
            freight.PricingType,
            freight.ExpectedPrice,
            proposal.Value);

        var now = DateTime.UtcNow;
        var previousAmount = quotation.QuotationAmount;
        var previousStatus = quotation.QuotationStatus;

        quotation.QuotationAmount = proposal.Value;

        ApplyStatusChange(
            quotation,
            QuotationRules.QuotationAction.DriverAcceptShipperProposal,
            now);

        quotation.LastNegotiatedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            sequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverAcceptShipperProposal),
            previousAmount,
            proposal.Value,
            (byte)previousStatus,
            (byte)quotation.QuotationStatus,
            driverUserId,
            OperatorType.Driver,
            "司机接受货主议价金额。",
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 货主接受报价，并在同一事务内创建成交记录（DB08）。
    /// </summary>
    public async Task<QuotationDto> AcceptAsync(
        long shipperUserId,
        long quotationId,
        CancellationToken cancellationToken = default)
    {
        // 先取报价归属货源，以便按「货源行 → 报价行」的固定顺序加锁。
        var freightId = await _dbContext.Quotations
            .AsNoTracking()
            .Where(x => x.Id == quotationId)
            .Select(x => (long?)x.FreightId)
            .SingleOrDefaultAsync(cancellationToken);

        if (freightId is null)
        {
            throw new KeyNotFoundException("报价不存在。");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var freight = await LockFreightForAcceptAsync(
            freightId.Value,
            cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByPublisherAsync(
            quotation,
            shipperUserId,
            cancellationToken);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.ShipperAccept))
        {
            throw new InvalidOperationException(
                "当前报价状态不允许接受。");
        }

        // 版本一致性校验：
        // 报价绑定的货源版本必须与货源当前版本一致。
        if (quotation.FreightVersion != freight.FreightVersion)
        {
            throw new InvalidOperationException(
                "货源内容已变更，该报价已失效，请等待司机重新报价。");
        }

        // 报价金额与币种有效性。
        QuotationRules.ValidateAmount(
            freight.PricingType,
            freight.ExpectedPrice,
            quotation.QuotationAmount);

        QuotationRules.ValidateCurrency(
            freight.CurrencyCode,
            quotation.CurrencyCode);

        // 司机与车辆资格仍然有效的校验。
        var driverUserId = await ResolveDriverUserIdAsync(
            quotation.DriverId,
            cancellationToken);

        var driver = await LoadQualifiedDriverAsync(
            driverUserId,
            cancellationToken);

        var vehicle = await LoadQuotableVehicleAsync(
            quotation.VehicleId,
            cancellationToken);

        if (vehicle.OwnerUserId != driver.UserId)
        {
            var hasAuthorization =
                await _authorizationService.HasActiveAuthorizationAsync(
                    driver.Id,
                    vehicle.Id,
                    null,
                    cancellationToken);

            if (!hasAuthorization)
            {
                throw new InvalidOperationException(
                    "报价对应的车辆授权已失效。");
            }
        }

        var now = DateTime.UtcNow;

        // 1) 报价：有效 → 已接受，写入报价历史。
        var previousQuotationStatus = quotation.QuotationStatus;

        ApplyStatusChange(
            quotation,
            QuotationRules.QuotationAction.ShipperAccept,
            now);

        quotation.AcceptedAt = now;

        var acceptSequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            acceptSequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.ShipperAccept),
            quotation.QuotationAmount,
            quotation.QuotationAmount,
            (byte)previousQuotationStatus,
            (byte)quotation.QuotationStatus,
            shipperUserId,
            OperatorType.Shipper,
            "货主接受报价。",
            now);

        // 2) 创建成交主记录（含快照）。
        var deal = CreateDeal(freight, quotation, vehicle, now);

        _dbContext.FreightDeals.Add(deal);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        when (IsUniqueConstraintViolation(ex))
        {
            // UQ_FreightDeals_Freight / UQ_FreightDeals_Quotation 兜底。
            throw new InvalidOperationException(
                "该货源或报价已生成成交记录。");
        }

        // 3) 成交首条历史：刚创建的成交不存在并发写入，序号固定为 1。
        _dealWriter.Write(
            deal.Id,
            1,
            FreightDealActionType.DealCreated,
            null,
            FreightDealStatus.Active,
            shipperUserId,
            OperatorType.Shipper,
            null,
            "货主接受报价形成成交。",
            now);

        // 4) 报价：已接受 → 已成交，写入系统成交历史。
        var previousStatusBeforeDeal = quotation.QuotationStatus;

        quotation.QuotationStatus = QuotationStatus.Dealed;
        quotation.IsActive = false;
        quotation.UpdatedAt = now;

        var dealSequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            dealSequenceNumber,
            quotation.FreightVersion,
            QuotationActionType.SystemDealCompleted,
            quotation.QuotationAmount,
            quotation.QuotationAmount,
            (byte)previousStatusBeforeDeal,
            (byte)QuotationStatus.Dealed,
            null,
            OperatorType.System,
            "成交已创建，报价推进为已成交。",
            now);

        // 5) 失效同货源其他未完成报价，并逐条写入报价历史。
        await InvalidateOtherQuotationsAsync(
            freight.Id,
            quotation.Id,
            now,
            cancellationToken);

        // 6) 货源状态更新为已成交。
        freight.FreightStatus = FreightStatus.Dealed;
        freight.UpdatedAt = now;

        // 7) 成交审计记录，与成交创建在同一事务内提交。
        _auditLogWriter.Add(
            new AuditLogEntry
            {
                ActorUserId = shipperUserId,
                ActorType = AuditOperatorType.NormalUser,
                ModuleCode = AuditLogCodes.Modules.Deal,
                ActionCode = AuditLogCodes.Actions.DealCreate,
                ResourceType = AuditLogCodes.ResourceTypes.Deal,
                ResourceId = deal.DealNo,
                ActionResult = AuditActionResult.Success,
                ActionSummary = $"接受报价并创建成交记录 {deal.DealNo}。"
            });

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 货主拒绝报价。
    /// </summary>
    public async Task<QuotationDto> RejectAsync(
        long shipperUserId,
        long quotationId,
        RejectQuotationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByPublisherAsync(
            quotation,
            shipperUserId,
            cancellationToken);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.ShipperReject))
        {
            throw new InvalidOperationException(
                "当前报价状态不允许拒绝。");
        }

        var now = DateTime.UtcNow;
        var previousStatus = quotation.QuotationStatus;

        ApplyStatusChange(
            quotation,
            QuotationRules.QuotationAction.ShipperReject,
            now);

        quotation.RejectedAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            sequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.ShipperReject),
            quotation.QuotationAmount,
            quotation.QuotationAmount,
            (byte)previousStatus,
            (byte)quotation.QuotationStatus,
            shipperUserId,
            OperatorType.Shipper,
            request.Reason,
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 司机撤回报价。
    /// </summary>
    public async Task<QuotationDto> WithdrawAsync(
        long driverUserId,
        long quotationId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var quotation = await LoadQuotationForUpdateAsync(
            quotationId,
            cancellationToken);

        await EnsureOperationByDriver(quotation, driverUserId);

        if (!QuotationRules.CanExecute(
                quotation.QuotationStatus,
                QuotationRules.QuotationAction.DriverWithdraw))
        {
            throw new InvalidOperationException(
                "当前报价状态不允许撤回。");
        }

        var now = DateTime.UtcNow;
        var previousStatus = quotation.QuotationStatus;

        ApplyStatusChange(
            quotation,
            QuotationRules.QuotationAction.DriverWithdraw,
            now);

        quotation.WithdrawnAt = now;

        var sequenceNumber =
            await _recordWriter.AllocateSequenceNumberAsync(
                quotationId,
                cancellationToken);

        _recordWriter.Write(
            quotationId,
            sequenceNumber,
            quotation.FreightVersion,
            QuotationRules.GetActionType(
                QuotationRules.QuotationAction.DriverWithdraw),
            quotation.QuotationAmount,
            quotation.QuotationAmount,
            (byte)previousStatus,
            (byte)quotation.QuotationStatus,
            driverUserId,
            OperatorType.Driver,
            "司机撤回报价。",
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 查询报价详情。
    /// </summary>
    public async Task<QuotationDto> GetAsync(
        long requesterUserId,
        long quotationId,
        CancellationToken cancellationToken = default)
    {
        var quotation = await _dbContext.Quotations
            .AsNoTracking()
            .Where(x => x.Id == quotationId)
            .SingleOrDefaultAsync(cancellationToken);

        if (quotation is null)
        {
            throw new KeyNotFoundException("报价不存在。");
        }

        await EnsureVisibleAsync(quotation, requesterUserId, cancellationToken);

        return MapToDto(quotation);
    }

    /// <summary>
    /// 查询某货源收到的报价列表。
    /// </summary>
    public async Task<IReadOnlyList<QuotationDto>> GetByFreightAsync(
        long requesterUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var freight = await _dbContext.Freights
            .AsNoTracking()
            .Where(x => x.Id == freightId)
            .SingleOrDefaultAsync(cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在。");
        }

        var isPublisher = freight.PublisherUserId == requesterUserId;

        var quotations = await _dbContext.Quotations
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .OrderByDescending(x => x.SubmittedAt)
            .ToListAsync(cancellationToken);

        if (isPublisher)
        {
            return quotations.Select(MapToDto).ToList();
        }

        // 非发布人只能查看本人的报价（包含历史已注销司机档案下的报价记录）。
        var driverIds = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == requesterUserId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (driverIds.Count == 0)
        {
            return [];
        }

        return quotations
            .Where(x => driverIds.Contains(x.DriverId))
            .Select(MapToDto)
            .ToList();
    }

    /// <summary>
    /// 查询当前用户全部司机档案的报价分页列表（含货源摘要与最新议价提示）。
    /// </summary>
    public async Task<MyQuotationPageDto> GetMyQuotationsAsync(
        long requesterUserId,
        int pageIndex,
        int pageSize,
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

        // 包含历史已注销司机档案下的报价，与 GetByFreightAsync 口径一致。
        var driverIds = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == requesterUserId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (driverIds.Count == 0)
        {
            return new MyQuotationPageDto
            {
                Items = [],
                TotalCount = 0,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        var baseQuery = _dbContext.Quotations
            .AsNoTracking()
            .Where(x => driverIds.Contains(x.DriverId));

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var rows = await baseQuery
            .OrderByDescending(x => x.SubmittedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Join(
                _dbContext.Freights.AsNoTracking(),
                quotation => quotation.FreightId,
                freight => freight.Id,
                (quotation, freight) => new { quotation, freight })
            .ToListAsync(cancellationToken);

        var quotationIds = rows
            .Select(x => x.quotation.Id)
            .ToList();

        var latestRecords = quotationIds.Count == 0
            ? new Dictionary<long, QuotationRecord>()
            : (await _dbContext.QuotationRecords
                .AsNoTracking()
                .Where(x => quotationIds.Contains(x.QuotationId))
                .OrderByDescending(x => x.SequenceNumber)
                .ToListAsync(cancellationToken))
            .GroupBy(x => x.QuotationId)
            .ToDictionary(x => x.Key, x => x.First());

        var items = rows
            .Select(x =>
            {
                latestRecords.TryGetValue(x.quotation.Id, out var latest);
                return new MyQuotationListItemDto
                {
                    Id = x.quotation.Id,
                    QuotationNo = x.quotation.QuotationNo,
                    FreightId = x.freight.Id,
                    FreightTitle = x.freight.FreightTitle,
                    OriginProvinceCode = x.freight.OriginProvinceCode,
                    OriginCityCode = x.freight.OriginCityCode,
                    DestinationProvinceCode = x.freight.DestinationProvinceCode,
                    DestinationCityCode = x.freight.DestinationCityCode,
                    ExpectedPrice = x.freight.ExpectedPrice,
                    FreightStatus = x.freight.FreightStatus,
                    QuotationAmount = x.quotation.QuotationAmount,
                    CurrencyCode = x.quotation.CurrencyCode,
                    QuotationStatus = x.quotation.QuotationStatus,
                    NegotiationRound = x.quotation.NegotiationRound,
                    VehiclePlateNumberSnapshot =
                        x.quotation.VehiclePlateNumberSnapshot,
                    LatestRecordActionType = latest?.ActionType,
                    LatestRecordAmount = latest?.CurrentAmount,
                    SubmittedAt = x.quotation.SubmittedAt,
                    LastNegotiatedAt = x.quotation.LastNegotiatedAt
                };
            })
            .ToList();

        return new MyQuotationPageDto
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// 加载可报价的货源。
    /// 必须处于招募中、审核通过且未过期。
    /// </summary>
    private async Task<FreightSnapshot> LoadQuotableFreightAsync(
        long freightId,
        CancellationToken cancellationToken)
    {
        var freight = await _dbContext.Freights
            .AsNoTracking()
            .Where(x => x.Id == freightId)
            .Select(x => new FreightSnapshot
            {
                Id = x.Id,
                PublisherUserId = x.PublisherUserId,
                FreightVersion = x.FreightVersion,
                FreightStatus = x.FreightStatus,
                AuditStatus = x.AuditStatus,
                PricingType = x.PricingType,
                ExpectedPrice = x.ExpectedPrice,
                CurrencyCode = x.CurrencyCode,
                VisibilityType = x.VisibilityType,
                ExpiresAt = x.ExpiresAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (freight is null)
        {
            throw new InvalidOperationException("货源不存在。");
        }

        if (freight.FreightStatus != FreightStatus.Recruiting)
        {
            throw new InvalidOperationException(
                "货源当前状态不允许报价。");
        }

        if (freight.AuditStatus != FreightAuditStatus.Approved)
        {
            throw new InvalidOperationException(
                "货源尚未审核通过，不能报价。");
        }

        if (freight.ExpiresAt.HasValue
            && freight.ExpiresAt.Value <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("货源已过期，不能报价。");
        }

        return freight;
    }

    /// <summary>
    /// 校验司机对货源的可见性。
    /// 仅指定司机可见的货源，只有在指定名单中的司机才能报价。
    /// </summary>
    /// <param name="freight">货源快照。</param>
    /// <param name="driverId">司机档案标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    private async Task EnsureFreightVisibleAsync(
        FreightSnapshot freight,
        long driverId,
        CancellationToken cancellationToken)
    {
        if (freight.VisibilityType == FreightVisibilityType.Public)
        {
            return;
        }

        var isTarget = await _dbContext.FreightTargets
            .AsNoTracking()
            .AnyAsync(
                x => x.FreightId == freight.Id
                     && x.TargetDriverId == driverId,
                cancellationToken);

        if (!isTarget)
        {
            throw new InvalidOperationException(
                "该货源未对当前司机开放，不能报价。");
        }
    }

    /// <summary>
    /// 加载具备报价资格的司机。
    /// </summary>
    private async Task<DriverSnapshot> LoadQualifiedDriverAsync(
        long driverUserId,
        CancellationToken cancellationToken)
    {
        var qualification = await _qualificationService.EvaluateAsync(
            driverUserId,
            cancellationToken);

        if (!qualification.IsQualified)
        {
            // 聚合全部失败项的未满足原因与补充指引，便于司机直接定位补足操作。
            var details = qualification.Checks
                .Where(x => !x.Passed)
                .Select(x =>
                {
                    var reason = x.Message?.EndsWith("。") == true
                        ? x.Message[..^1]
                        : x.Message ?? x.Name;

                    return x.Guidance is null
                        ? $"{reason}。"
                        : $"{reason}，{x.Guidance}";
                });

            throw new InvalidOperationException(
                $"不满足报价资格：{string.Join("；", details)}");
        }

        return new DriverSnapshot
        {
            Id = qualification.DriverId!.Value,
            UserId = driverUserId
        };
    }

    /// <summary>
    /// 加载可报价的车辆。
    /// </summary>
    private async Task<VehicleSnapshot> LoadQuotableVehicleAsync(
        long vehicleId,
        CancellationToken cancellationToken)
    {
        var vehicle = await _dbContext.Vehicles
            .AsNoTracking()
            .Where(x => x.Id == vehicleId)
            .Select(x => new VehicleSnapshot
            {
                Id = x.Id,
                OwnerUserId = x.OwnerUserId,
                PlateNumber = x.PlateNumber,
                VehicleType = x.VehicleType,
                VehicleLength = x.VehicleLength,
                LoadWeight = x.LoadWeight,
                VehicleStatus = x.VehicleStatus,
                AuditStatus = x.AuditStatus
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (vehicle is null)
        {
            throw new InvalidOperationException("车辆不存在。");
        }

        if (vehicle.VehicleStatus != VehicleStatus.Normal)
        {
            throw new InvalidOperationException(
                "所选车辆已被禁用或注销，请在「我的车辆」中更换可用车辆。");
        }

        if (vehicle.AuditStatus != VehicleAuditStatus.Approved)
        {
            throw new InvalidOperationException(
                "车辆资料尚未审核通过，请提交车辆资料审核，通过后再报价。");
        }

        return vehicle;
    }

    /// <summary>
    /// 加载报价并锁定行。
    /// </summary>
    private async Task<Quotation> LoadQuotationForUpdateAsync(
        long quotationId,
        CancellationToken cancellationToken)
    {
        var quotation = await _dbContext.Quotations
            .FromSql(
                $"""
                 SELECT * FROM dbo.Quotations WITH (UPDLOCK, ROWLOCK)
                 WHERE Id = {quotationId}
                 """)
            .SingleOrDefaultAsync(cancellationToken);

        if (quotation is null)
        {
            throw new KeyNotFoundException("报价不存在。");
        }

        return quotation;
    }

    /// <summary>
    /// 校验操作人是报价对应的司机。
    /// </summary>
    private async Task EnsureOperationByDriver(
        Quotation quotation,
        long driverUserId,
        CancellationToken cancellationToken = default)
    {
        var ownerUserId = await _dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.Id == quotation.DriverId)
            .Select(x => (long?)x.UserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (ownerUserId != driverUserId)
        {
            throw new InvalidOperationException(
                "只有报价对应的司机可以执行该操作。");
        }
    }

    /// <summary>
    /// 校验操作人是货源发布人。
    /// </summary>
    private async Task EnsureOperationByPublisherAsync(
        Quotation quotation,
        long shipperUserId,
        CancellationToken cancellationToken)
    {
        var publisherUserId = await _dbContext.Freights
            .AsNoTracking()
            .Where(x => x.Id == quotation.FreightId)
            .Select(x => (long?)x.PublisherUserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (publisherUserId != shipperUserId)
        {
            throw new InvalidOperationException(
                "只有货源发布人可以执行该操作。");
        }
    }

    /// <summary>
    /// 校验请求人对报价的可见性。
    /// 发布人、报价司机可见；其他人不可见。
    /// </summary>
    private async Task EnsureVisibleAsync(
        Quotation quotation,
        long requesterUserId,
        CancellationToken cancellationToken)
    {
        var publisherUserId = await _dbContext.Freights
            .AsNoTracking()
            .Where(x => x.Id == quotation.FreightId)
            .Select(x => (long?)x.PublisherUserId)
            .SingleOrDefaultAsync(cancellationToken);

        if (publisherUserId == requesterUserId)
        {
            return;
        }

        await EnsureOperationByDriver(
            quotation,
            requesterUserId,
            cancellationToken);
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
            throw new InvalidOperationException("司机档案不存在。");
        }

        return userId.Value;
    }

    /// <summary>
    /// 锁定货源行并做报价提交前的二次校验。
    /// 与接受报价的加锁顺序保持一致（先货源后报价）。
    /// </summary>
    private async Task<Freight> LockFreightForSubmitAsync(
        long freightId,
        CancellationToken cancellationToken)
    {
        var freight = await _dbContext.Freights
            .FromSql(
                $"""
                 SELECT * FROM dbo.Freights WITH (UPDLOCK, ROWLOCK)
                 WHERE Id = {freightId}
                 """)
            .SingleOrDefaultAsync(cancellationToken);

        if (freight is null)
        {
            throw new InvalidOperationException("货源不存在。");
        }

        if (freight.FreightStatus != FreightStatus.Recruiting)
        {
            throw new InvalidOperationException(
                "货源当前状态不允许报价。");
        }

        if (freight.AuditStatus != FreightAuditStatus.Approved)
        {
            throw new InvalidOperationException(
                "货源尚未审核通过，不能报价。");
        }

        if (freight.ExpiresAt.HasValue
            && freight.ExpiresAt.Value <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("货源已过期，不能报价。");
        }

        return freight;
    }

    /// <summary>
    /// 锁定货源行并校验成交条件。
    /// </summary>
    private async Task<Freight> LockFreightForAcceptAsync(
        long freightId,
        CancellationToken cancellationToken)
    {
        var freight = await _dbContext.Freights
            .FromSql(
                $"""
                 SELECT * FROM dbo.Freights WITH (UPDLOCK, ROWLOCK)
                 WHERE Id = {freightId}
                 """)
            .SingleOrDefaultAsync(cancellationToken);

        if (freight is null)
        {
            throw new InvalidOperationException("货源不存在。");
        }

        if (freight.FreightStatus != FreightStatus.Recruiting)
        {
            throw new InvalidOperationException(
                "货源当前状态不允许成交。");
        }

        if (freight.AuditStatus != FreightAuditStatus.Approved)
        {
            throw new InvalidOperationException(
                "货源尚未审核通过，不能成交。");
        }

        if (freight.ExpiresAt.HasValue
            && freight.ExpiresAt.Value <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("货源已过期，不能成交。");
        }

        return freight;
    }

    /// <summary>
    /// 失效同货源其他未完成报价，并逐条写入报价历史。
    /// MUST 在成交事务内调用。
    /// </summary>
    private async Task InvalidateOtherQuotationsAsync(
        long freightId,
        long acceptedQuotationId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var quotations = await _dbContext.Quotations
            .Where(x =>
                x.FreightId == freightId
                && x.Id != acceptedQuotationId
                && (x.QuotationStatus
                        == QuotationStatus.PendingShipperConfirmation
                    || x.QuotationStatus == QuotationStatus.Negotiating))
            .ToListAsync(cancellationToken);

        foreach (var quotation in quotations)
        {
            var previousStatus = quotation.QuotationStatus;

            // 历史序号必须并发安全：
            // 委托统一写入器锁定报价主记录后分配序号。
            var sequenceNumber =
                await _recordWriter.AllocateSequenceNumberAsync(
                    quotation.Id,
                    cancellationToken);

            quotation.QuotationStatus = QuotationStatus.Invalidated;
            quotation.IsActive = false;
            quotation.InvalidatedAt = now;
            quotation.UpdatedAt = now;

            _recordWriter.Write(
                quotation.Id,
                sequenceNumber,
                quotation.FreightVersion,
                QuotationActionType.SystemInvalidated,
                quotation.QuotationAmount,
                quotation.QuotationAmount,
                (byte)previousStatus,
                (byte)QuotationStatus.Invalidated,
                null,
                OperatorType.System,
                "货源已成交，报价自动失效。",
                now);
        }
    }

    /// <summary>
    /// 按成交时刻的货源与车辆信息构造成交记录及快照。
    /// 地址密文按值复制，避免后续资料修改影响已保存快照。
    /// </summary>
    private static FreightDeal CreateDeal(
        Freight freight,
        Quotation quotation,
        VehicleSnapshot vehicle,
        DateTime now)
    {
        return new FreightDeal
        {
            DealNo = GenerateDealNo(),
            FreightId = freight.Id,
            QuotationId = quotation.Id,
            PublisherUserId = freight.PublisherUserId,
            DriverId = quotation.DriverId,
            VehicleId = quotation.VehicleId,
            FreightVersion = quotation.FreightVersion,
            DealAmount = quotation.QuotationAmount,
            CurrencyCode = quotation.CurrencyCode,
            DealStatus = FreightDealStatus.Active,
            DealRemark = null,
            AcceptedAt = now,
            FreightTitleSnapshot = freight.FreightTitle,
            CargoNameSnapshot = freight.CargoName,
            CargoDescriptionSnapshot = freight.CargoDescription,
            WeightSnapshot = freight.Weight,
            WeightUnitSnapshot = freight.WeightUnit,
            VolumeSnapshot = freight.Volume,
            VolumeUnitSnapshot = freight.VolumeUnit,
            QuantitySnapshot = freight.Quantity,
            QuantityUnitSnapshot = freight.QuantityUnit,
            OriginProvinceCodeSnapshot = freight.OriginProvinceCode,
            OriginCityCodeSnapshot = freight.OriginCityCode,
            OriginDistrictCodeSnapshot = freight.OriginDistrictCode,
            OriginAddressCiphertextSnapshot =
                freight.OriginAddressCiphertext?.ToArray(),
            DestinationProvinceCodeSnapshot =
                freight.DestinationProvinceCode,
            DestinationCityCodeSnapshot = freight.DestinationCityCode,
            DestinationDistrictCodeSnapshot =
                freight.DestinationDistrictCode,
            DestinationAddressCiphertextSnapshot =
                freight.DestinationAddressCiphertext?.ToArray(),
            LoadingTimeTypeSnapshot = freight.LoadingTimeType,
            LoadingStartAtSnapshot = freight.LoadingStartAt,
            LoadingEndAtSnapshot = freight.LoadingEndAt,
            RequiredVehicleTypeSnapshot = freight.RequiredVehicleType,
            VehiclePlateNumberSnapshot = vehicle.PlateNumber,
            VehicleTypeSnapshot = vehicle.VehicleType,
            VehicleLengthSnapshot = vehicle.VehicleLength,
            VehicleLoadWeightSnapshot = vehicle.LoadWeight,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    /// <summary>
    /// 生成成交编号。
    /// </summary>
    private static string GenerateDealNo()
    {
        return $"D{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    /// <summary>
    /// 应用状态变更并同步待处理名额标识。
    /// </summary>
    private static void ApplyStatusChange(
        Quotation quotation,
        QuotationRules.QuotationAction action,
        DateTime now)
    {
        quotation.QuotationStatus =
            QuotationRules.GetTargetStatus(action);

        quotation.IsActive =
            QuotationRules.RequiresActiveFlag(quotation.QuotationStatus);

        quotation.UpdatedAt = now;
    }

    /// <summary>
    /// 判断异常是否为唯一约束冲突。
    /// </summary>
    private static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
               && sqlException.Number is 2601 or 2627;
    }

    /// <summary>
    /// 生成报价编号。
    /// </summary>
    private static string GenerateQuotationNo()
    {
        return $"Q{DateTime.UtcNow:yyyyMMddHHmmss}"
               + $"{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    }

    /// <summary>
    /// 映射报价实体为 DTO。
    /// </summary>
    private static QuotationDto MapToDto(Quotation quotation)
    {
        return new QuotationDto
        {
            Id = quotation.Id,
            QuotationNo = quotation.QuotationNo,
            FreightId = quotation.FreightId,
            DriverId = quotation.DriverId,
            VehicleId = quotation.VehicleId,
            FreightVersion = quotation.FreightVersion,
            QuotationAmount = quotation.QuotationAmount,
            CurrencyCode = quotation.CurrencyCode,
            QuotationRemark = quotation.QuotationRemark,
            QuotationStatus = quotation.QuotationStatus,
            NegotiationRound = quotation.NegotiationRound,
            IsActive = quotation.IsActive,
            SubmittedAt = quotation.SubmittedAt,
            LastNegotiatedAt = quotation.LastNegotiatedAt,
            AcceptedAt = quotation.AcceptedAt,
            RejectedAt = quotation.RejectedAt,
            WithdrawnAt = quotation.WithdrawnAt,
            InvalidatedAt = quotation.InvalidatedAt,
            VehiclePlateNumberSnapshot = quotation.VehiclePlateNumberSnapshot,
            VehicleTypeSnapshot = quotation.VehicleTypeSnapshot,
            VehicleLengthSnapshot = quotation.VehicleLengthSnapshot,
            VehicleLoadWeightSnapshot = quotation.VehicleLoadWeightSnapshot,
            CreatedAt = quotation.CreatedAt,
            UpdatedAt = quotation.UpdatedAt
        };
    }

    /// <summary>
    /// 货源快照。
    /// </summary>
    private sealed class FreightSnapshot
    {
        public long Id { get; init; }

        public long PublisherUserId { get; init; }

        public int FreightVersion { get; init; }

        public FreightStatus FreightStatus { get; init; }

        public FreightAuditStatus AuditStatus { get; init; }

        public FreightPricingType PricingType { get; init; }

        public decimal? ExpectedPrice { get; init; }

        public string CurrencyCode { get; init; } = "CNY";

        public FreightVisibilityType VisibilityType { get; init; }

        public DateTime? ExpiresAt { get; init; }
    }

    /// <summary>
    /// 司机快照。
    /// </summary>
    private sealed class DriverSnapshot
    {
        public long Id { get; init; }

        public long UserId { get; init; }
    }

    /// <summary>
    /// 车辆快照。
    /// </summary>
    private sealed class VehicleSnapshot
    {
        public long Id { get; init; }

        public long OwnerUserId { get; init; }

        public string PlateNumber { get; init; } = null!;

        public VehicleType VehicleType { get; init; }

        public decimal? VehicleLength { get; init; }

        public decimal? LoadWeight { get; init; }

        public VehicleStatus VehicleStatus { get; init; }

        public VehicleAuditStatus AuditStatus { get; init; }
    }
}
