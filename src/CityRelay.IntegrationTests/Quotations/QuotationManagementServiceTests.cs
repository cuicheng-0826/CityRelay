using CityRelay.Application.Quotations;
using CityRelay.Application.Quotations.Models;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.Infrastructure.Services.Audits;
using CityRelay.Infrastructure.Services.Deals;
using CityRelay.Infrastructure.Services.Quotations;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Quotations;

/// <summary>
/// 报价与议价服务集成测试。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class QuotationManagementServiceTests
{
    [TestMethod]
    public async Task Submit_ShouldCreateQuotationWithPendingStatusAndHistory()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var result = await service.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            result.QuotationStatus);

        Assert.IsTrue(result.IsActive);
        Assert.AreEqual(0, result.NegotiationRound);
        Assert.AreEqual(1, result.FreightVersion);
        Assert.AreEqual("沪A12345", result.VehiclePlateNumberSnapshot);

        // 首条历史：前金额为空，序号为 1。
        var history = await recordService.GetHistoryAsync(
            driverUserId, result.Id);

        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(1, history[0].SequenceNumber);
        Assert.IsNull(history[0].PreviousAmount);
        Assert.AreEqual(1200.00m, history[0].CurrentAmount);
        Assert.AreEqual(
            QuotationActionType.DriverSubmitted, history[0].ActionType);
        Assert.AreEqual(OperatorType.Driver, history[0].OperatorType);
    }

    [TestMethod]
    public async Task Submit_WithFixedPricing_ShouldRejectAmountNotEqualExpectedPrice()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext,
            publisherId,
            FreightPricingType.Fixed,
            1000.00m);

        await Assert.ThrowsExceptionAsync<ArgumentException>(
            async () => await service.SubmitAsync(
                driverUserId,
                new SubmitQuotationRequest
                {
                    FreightId = freightId,
                    VehicleId = vehicleId,
                    QuotationAmount = 1200.00m
                }));
    }

    [TestMethod]
    public async Task Submit_WithoutValidAuthorization_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);

        // 车辆属于另一用户，且没有授权。
        var ownerId = await FreightTestHelper.CreateUserAsync(
            dbContext, "车主");
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, ownerId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var exception = await Assert.ThrowsExceptionAsync<
            InvalidOperationException>(
            async () => await service.SubmitAsync(
                driverUserId,
                new SubmitQuotationRequest
                {
                    FreightId = freightId,
                    VehicleId = vehicleId,
                    QuotationAmount = 1200.00m
                }));

        StringAssert.Contains(exception.Message, "授权");
    }

    [TestMethod]
    public async Task Submit_WithValidAuthorization_ShouldSucceed()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        var driverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var ownerId = await FreightTestHelper.CreateUserAsync(
            dbContext, "车主");
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, ownerId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        await QuotationTestHelper.CreateAuthorizationAsync(
            dbContext, driverId, vehicleId, ownerId);

        var result = await service.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            result.QuotationStatus);
    }

    [TestMethod]
    public async Task Submit_DuplicateActiveQuotation_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var request = new SubmitQuotationRequest
        {
            FreightId = freightId,
            VehicleId = vehicleId,
            QuotationAmount = 1200.00m
        };

        await service.SubmitAsync(driverUserId, request);

        var exception = await Assert.ThrowsExceptionAsync<
            InvalidOperationException>(
            async () => await service.SubmitAsync(driverUserId, request));

        StringAssert.Contains(exception.Message, "有效报价");
    }

    [TestMethod]
    public async Task Submit_ForNonRecruitingFreight_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        // 改为草稿状态。
        var freight = await dbContext.Freights
            .SingleAsync(x => x.Id == freightId);

        freight.FreightStatus = FreightStatus.Draft;
        await dbContext.SaveChangesAsync();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.SubmitAsync(
                driverUserId,
                new SubmitQuotationRequest
                {
                    FreightId = freightId,
                    VehicleId = vehicleId,
                    QuotationAmount = 1200.00m
                }));
    }

    [TestMethod]
    public async Task Submit_ForAssignedDriversOnlyFreight_WithoutTarget_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext,
            publisherId,
            visibilityType: FreightVisibilityType.AssignedDriversOnly);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.SubmitAsync(
                driverUserId,
                new SubmitQuotationRequest
                {
                    FreightId = freightId,
                    VehicleId = vehicleId,
                    QuotationAmount = 1200.00m
                }));
    }

    [TestMethod]
    public async Task ModifyAmount_ShouldUpdateAmountAndKeepStatus()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var result = await service.ModifyAmountAsync(
            driverUserId,
            quotationId,
            new ModifyQuotationAmountRequest
            {
                QuotationAmount = 1500.00m,
                Remark = "调整报价"
            });

        Assert.AreEqual(1500.00m, result.QuotationAmount);
        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            result.QuotationStatus);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual(2, history[1].SequenceNumber);
        Assert.AreEqual(1200.00m, history[1].PreviousAmount);
        Assert.AreEqual(1500.00m, history[1].CurrentAmount);
        Assert.AreEqual(
            QuotationActionType.DriverModified, history[1].ActionType);
    }

    [TestMethod]
    public async Task ModifyAmount_ByOtherDriver_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, _) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "其他司机");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.ModifyAmountAsync(
                otherUserId,
                quotationId,
                new ModifyQuotationAmountRequest
                {
                    QuotationAmount = 1500.00m
                }));
    }

    [TestMethod]
    public async Task ModifyAmount_WhileNegotiating_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        await service.ProposeNegotiationAsync(
            publisherId,
            quotationId,
            new ProposeNegotiationRequest
            {
                ProposedAmount = 1000.00m
            });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.ModifyAmountAsync(
                driverUserId,
                quotationId,
                new ModifyQuotationAmountRequest
                {
                    QuotationAmount = 1500.00m
                }));
    }

    [TestMethod]
    public async Task ProposeNegotiation_ShouldMoveToNegotiatingAndIncrementRound()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        var result = await service.ProposeNegotiationAsync(
            publisherId,
            quotationId,
            new ProposeNegotiationRequest
            {
                ProposedAmount = 1000.00m,
                Remark = "价格偏高"
            });

        Assert.AreEqual(QuotationStatus.Negotiating, result.QuotationStatus);
        Assert.AreEqual(1, result.NegotiationRound);
        Assert.IsNotNull(result.LastNegotiatedAt);

        // 货主提出议价金额不改写报价金额。
        Assert.AreEqual(1200.00m, result.QuotationAmount);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(2, history.Count);
        Assert.AreEqual(
            QuotationActionType.ShipperNegotiationProposed,
            history[1].ActionType);

        Assert.AreEqual(OperatorType.Shipper, history[1].OperatorType);
        Assert.AreEqual(1000.00m, history[1].CurrentAmount);
    }

    [TestMethod]
    public async Task ProposeNegotiation_ByNonPublisher_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, _) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "其他用户");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.ProposeNegotiationAsync(
                otherUserId,
                quotationId,
                new ProposeNegotiationRequest
                {
                    ProposedAmount = 1000.00m
                }));
    }

    [TestMethod]
    public async Task CounterOffer_ShouldUpdateAmountAndStayNegotiating()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        await service.ProposeNegotiationAsync(
            publisherId,
            quotationId,
            new ProposeNegotiationRequest
            {
                ProposedAmount = 1000.00m
            });

        var result = await service.CounterOfferAsync(
            driverUserId,
            quotationId,
            new CounterOfferRequest
            {
                ProposedAmount = 1100.00m
            });

        Assert.AreEqual(1100.00m, result.QuotationAmount);
        Assert.AreEqual(QuotationStatus.Negotiating, result.QuotationStatus);
        Assert.AreEqual(2, result.NegotiationRound);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(3, history.Count);
        Assert.AreEqual(
            QuotationActionType.DriverCounterOffered, history[2].ActionType);
        Assert.AreEqual(1200.00m, history[2].PreviousAmount);
        Assert.AreEqual(1100.00m, history[2].CurrentAmount);
    }

    [TestMethod]
    public async Task AcceptShipperProposal_ShouldApplyProposalAmountAndReturnToPending()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        await service.ProposeNegotiationAsync(
            publisherId,
            quotationId,
            new ProposeNegotiationRequest
            {
                ProposedAmount = 1000.00m
            });

        var result = await service.AcceptShipperProposalAsync(
            driverUserId,
            quotationId);

        Assert.AreEqual(1000.00m, result.QuotationAmount);
        Assert.AreEqual(
            QuotationStatus.PendingShipperConfirmation,
            result.QuotationStatus);

        // 接受议价金额不是提出新金额，议价轮次不递增。
        Assert.AreEqual(1, result.NegotiationRound);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(3, history.Count);
        Assert.AreEqual(
            QuotationActionType.DriverAcceptedShipperProposal,
            history[2].ActionType);
    }

    [TestMethod]
    public async Task AcceptShipperProposal_WithoutNegotiatingState_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        // 待确认状态不接受货主议价金额。
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.AcceptShipperProposalAsync(
                driverUserId,
                quotationId));
    }

    [TestMethod]
    public async Task Accept_ShouldMoveToDealedAndCreateDeal()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        var result = await service.AcceptAsync(publisherId, quotationId);

        Assert.AreEqual(QuotationStatus.Dealed, result.QuotationStatus);
        Assert.IsFalse(result.IsActive);
        Assert.IsNotNull(result.AcceptedAt);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(3, history.Count);
        Assert.AreEqual(
            QuotationActionType.ShipperAccepted, history[1].ActionType);
        Assert.AreEqual(OperatorType.Shipper, history[1].OperatorType);
        Assert.AreEqual(
            QuotationActionType.SystemDealCompleted,
            history[2].ActionType);
        Assert.AreEqual(OperatorType.System, history[2].OperatorType);
        Assert.AreEqual(3, history[2].SequenceNumber);
        Assert.AreEqual((byte)QuotationStatus.Accepted, history[2].PreviousStatus);
        Assert.AreEqual((byte)QuotationStatus.Dealed, history[2].CurrentStatus);

        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.QuotationId == quotationId);

        Assert.AreEqual(FreightDealStatus.Active, deal.DealStatus);
        Assert.AreEqual(result.QuotationAmount, deal.DealAmount);

        var freight = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == deal.FreightId);

        Assert.AreEqual(FreightStatus.Dealed, freight.FreightStatus);
    }

    [TestMethod]
    public async Task Accept_WithStaleFreightVersion_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, _) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);
        var freightId = await GetFreightIdAsync(dbContext, quotationId);

        // 货源版本递增，报价仍绑定旧版本。
        // FreightVersion 属于唯一键 UQ_Freights_DealMatch，
        // EF 变更跟踪禁止修改键属性，改用 ExecuteUpdate 绕过。
        await dbContext.Freights
            .Where(x => x.Id == freightId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    x => x.FreightVersion,
                    x => x.FreightVersion + 1));

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.AcceptAsync(publisherId, quotationId));
    }

    [TestMethod]
    public async Task Accept_ByNonPublisher_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, _) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "其他用户");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.AcceptAsync(otherUserId, quotationId));
    }

    [TestMethod]
    public async Task Reject_ShouldMoveToRejectedAndReleaseActiveFlag()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        var result = await service.RejectAsync(
            publisherId,
            quotationId,
            new RejectQuotationRequest { Reason = "价格不合适" });

        Assert.AreEqual(QuotationStatus.Rejected, result.QuotationStatus);
        Assert.IsFalse(result.IsActive);
        Assert.IsNotNull(result.RejectedAt);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(
            QuotationActionType.ShipperRejected, history[1].ActionType);
    }

    [TestMethod]
    public async Task Withdraw_ShouldMoveToWithdrawn()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        var recordService = new QuotationRecordService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var result = await service.WithdrawAsync(
            driverUserId,
            quotationId);

        Assert.AreEqual(QuotationStatus.Withdrawn, result.QuotationStatus);
        Assert.IsFalse(result.IsActive);
        Assert.IsNotNull(result.WithdrawnAt);

        var history = await recordService.GetHistoryAsync(
            driverUserId, quotationId);

        Assert.AreEqual(
            QuotationActionType.DriverWithdrawn, history[1].ActionType);
    }

    [TestMethod]
    public async Task Withdraw_TerminalStatus_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);

        await service.RejectAsync(
            publisherId,
            quotationId,
            new RejectQuotationRequest { Reason = "拒绝" });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await service.WithdrawAsync(
                driverUserId,
                quotationId));
    }

    [TestMethod]
    public async Task GetByFreight_ShouldReturnOnlyOwnQuotationsForNonPublisher()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, _) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var publisherId = await GetPublisherIdAsync(dbContext, quotationId);
        var freightId = await GetFreightIdAsync(dbContext, quotationId);

        // 发布人可见全部报价。
        var publisherView = await service.GetByFreightAsync(
            publisherId, freightId);

        Assert.AreEqual(1, publisherView.Count);

        // 其他司机不可见。
        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "其他司机");

        var otherView = await service.GetByFreightAsync(
            otherUserId, freightId);

        Assert.AreEqual(0, otherView.Count);
    }

    [TestMethod]
    public async Task GetByFreight_WhenDriverHasReregisteredProfile_ShouldReturnHistoricalQuotation()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var (quotationId, driverUserId) =
            await CreateSubmittedQuotationAsync(dbContext, service);

        var freightId = await GetFreightIdAsync(dbContext, quotationId);

        var oldDriverId = await dbContext.Drivers
            .AsNoTracking()
            .Where(x => x.UserId == driverUserId)
            .Select(x => x.Id)
            .SingleAsync();

        await dbContext.Drivers
            .Where(x => x.Id == oldDriverId)
            .ExecuteUpdateAsync(x => x.SetProperty(
                d => d.DriverStatus,
                DriverStatus.Cancelled));

        await FreightTestHelper.CreateDriverAsync(
            dbContext,
            driverUserId,
            DriverStatus.Normal,
            DriverAuditStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var view = await service.GetByFreightAsync(driverUserId, freightId);

        Assert.AreEqual(1, view.Count);
        Assert.AreEqual(quotationId, view[0].Id);
    }

    [TestMethod]
    public async Task GetHistory_ByUnrelatedUser_ShouldBeRejected()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;

        var (quotationId, _) = await CreateSubmittedQuotationAsync(
            dbContext, CreateService(dbContext));

        var recordService = new QuotationRecordService(dbContext);

        var otherUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "无关用户");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            async () => await recordService.GetHistoryAsync(
                otherUserId,
                quotationId));
    }

    /// <summary>
    /// 创建报价管理服务。
    /// </summary>
    private static IQuotationManagementService CreateService(
        CityRelayDbContext dbContext)
    {
        return new QuotationManagementService(
            dbContext,
            new DriverQualificationService(dbContext),
            new DriverVehicleAuthorizationService(dbContext),
            new QuotationRecordWriter(dbContext),
            new FreightDealWriter(dbContext),
            new AuditLogWriter(dbContext, new TestRequestContext()));
    }

    /// <summary>
    /// 校验测试库是否已配置。
    /// </summary>
    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }

    /// <summary>
    /// 构造一份已提交的报价。
    /// </summary>
    private static async Task<(long QuotationId, long DriverUserId)>
        CreateSubmittedQuotationAsync(
            CityRelayDbContext dbContext,
            IQuotationManagementService service)
    {
        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "司机");
        await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var result = await service.SubmitAsync(
            driverUserId,
            new SubmitQuotationRequest
            {
                FreightId = freightId,
                VehicleId = vehicleId,
                QuotationAmount = 1200.00m
            });

        return (result.Id, driverUserId);
    }

    /// <summary>
    /// 读取报价对应的货源发布人。
    /// </summary>
    private static async Task<long> GetPublisherIdAsync(
        CityRelayDbContext dbContext,
        long quotationId)
    {
        dbContext.ChangeTracker.Clear();

        return await dbContext.Quotations
            .Where(x => x.Id == quotationId)
            .Select(x => x.Freight.PublisherUserId)
            .SingleAsync();
    }

    /// <summary>
    /// 读取报价对应的货源标识。
    /// </summary>
    private static async Task<long> GetFreightIdAsync(
        CityRelayDbContext dbContext,
        long quotationId)
    {
        dbContext.ChangeTracker.Clear();

        return await dbContext.Quotations
            .Where(x => x.Id == quotationId)
            .Select(x => x.FreightId)
            .SingleAsync();
    }

    /// <summary>
    /// 资格不满足提交报价：错误消息聚合全部失败项的未满足原因与补充指引。
    /// </summary>
    [TestMethod]
    public async Task Submit_WhenUnqualified_ShouldAggregateReasonsAndGuidance()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();

        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var publisherId = await FreightTestHelper.CreateUserAsync(
            dbContext, "货主");

        // 司机资料已审核通过但没有任何证件。
        var driverUserId = await FreightTestHelper.CreateUserAsync(
            dbContext, "无证司机");
        var driverId = await QuotationTestHelper.CreateQualifiedDriverAsync(
            dbContext, driverUserId);
        var certificates = await dbContext.DriverCertificates
            .Where(x => x.DriverId == driverId)
            .ToListAsync();
        dbContext.DriverCertificates.RemoveRange(certificates);
        await dbContext.SaveChangesAsync();

        var vehicleId = await QuotationTestHelper.CreateVehicleAsync(
            dbContext, driverUserId);
        var freightId = await QuotationTestHelper.CreateRecruitingFreightAsync(
            dbContext, publisherId);

        var exception = await Assert.ThrowsExceptionAsync<
            InvalidOperationException>(
            async () => await service.SubmitAsync(
                driverUserId,
                new SubmitQuotationRequest
                {
                    FreightId = freightId,
                    VehicleId = vehicleId,
                    QuotationAmount = 1200.00m
                }));

        Assert.IsTrue(
            exception.Message.StartsWith("不满足报价资格："),
            exception.Message);
        Assert.IsTrue(exception.Message.Contains("缺少有效证件：身份证、驾驶证"));
        Assert.IsTrue(exception.Message.Contains(
            "请在「司机证件」中登记身份证并提交审核"));
        Assert.IsTrue(exception.Message.Contains(
            "请在「司机证件」中登记驾驶证并提交审核"));
    }
}
