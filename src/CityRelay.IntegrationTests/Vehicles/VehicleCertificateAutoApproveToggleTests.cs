using CityRelay.Application.Vehicles.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Entities.Vehicles;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Configs;
using CityRelay.Infrastructure.Services.Vehicles;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Vehicles;

/// <summary>
/// 车辆证件人工审核开关集成测试：
/// 默认自动通过、被拒重提自动通过、开关开启进入待审核、开关状态与待审核数量、
/// 一键自动通过存量待审核（仅当前版本、审计留痕）与权限拒绝。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class VehicleCertificateAutoApproveToggleTests
{
    private static VehicleCertificateService CreateService(
        CityRelayDbContext dbContext)
    {
        return new VehicleCertificateService(
            dbContext,
            new SecurityCryptoService(
                Options.Create(new SecurityOptions())),
            RbacTestHelper.CreateAuditWriter(dbContext),
            new SystemConfigurationReader(dbContext));
    }

    private static async Task SeedManualAuditAsync(
        CityRelayDbContext dbContext,
        string configValue = "true")
    {
        var now = DateTime.UtcNow;

        dbContext.SystemConfigurations.Add(new SystemConfiguration
        {
            ConfigKey = SystemConfigurationReader.VehicleCertificateManualAuditKey,
            ConfigValue = configValue,
            ConfigGroup = "AUDIT",
            ConfigDescription = "车辆证件人工审核开关",
            IsEnabled = true,
            CreatedAt = now,
            UpdatedAt = now
        });

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "车辆证件开关测试用户")
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = UserStatus.Normal,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<long> CreateVehicleAsync(
        CityRelayDbContext dbContext,
        long ownerUserId)
    {
        var now = DateTime.UtcNow;
        var unique = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();

        var vehicle = new Vehicle
        {
            VehicleNo = Guid.NewGuid().ToString("N"),
            OwnerUserId = ownerUserId,
            PlateNumber = $"测{unique}",
            PlateNumberNormalized = $"测{unique}",
            VehicleType = VehicleType.Flatbed,
            VehicleStatus = VehicleStatus.Normal,
            AuditStatus = VehicleAuditStatus.NotSubmitted,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Vehicles.Add(vehicle);
        await dbContext.SaveChangesAsync();

        return vehicle.Id;
    }

    private static async Task<long> CreateCertificateDirectAsync(
        CityRelayDbContext dbContext,
        long vehicleId,
        VehicleCertificateType certificateType,
        VehicleCertificateStatus status,
        bool isCurrent = true,
        string? auditRemark = null,
        long? auditedByUserId = null)
    {
        var now = DateTime.UtcNow;
        var audited = auditedByUserId.HasValue || auditRemark is not null;

        var certificate = new VehicleCertificate
        {
            CertificateNo = $"VC{Guid.NewGuid():N}"[..20],
            VehicleId = vehicleId,
            CertificateType = (byte)certificateType,
            IsCurrent = isCurrent,
            CertificateStatus = (byte)status,
            AuditedByUserId = auditedByUserId,
            AuditedAt = audited ? now : null,
            AuditRemark = auditRemark,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.VehicleCertificates.Add(certificate);
        await dbContext.SaveChangesAsync();

        return certificate.Id;
    }

    private static async Task<byte[]> GetRowVersionAsync(
        CityRelayDbContext dbContext,
        long certificateId)
    {
        return await dbContext.VehicleCertificates
            .AsNoTracking()
            .Where(x => x.Id == certificateId)
            .Select(x => x.RowVersion)
            .SingleAsync();
    }

    [TestMethod]
    public async Task SubmitAudit_WhenManualAuditDisabledByDefault_ShouldAutoApproveImmediately()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType = VehicleCertificateType.VehicleLicense,
                CertificateNumber = "粤B123456",
                IssueDate = new DateOnly(2026, 1, 1),
                ExpiryDate = new DateOnly(2028, 1, 1)
            });

        dbContext.ChangeTracker.Clear();

        await service.SubmitAuditAsync(
            ownerUserId,
            certificateId,
            await GetRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Approved,
            certificate.CertificateStatus);
        Assert.AreEqual(
            VehicleCertificateService.AutoApproveAuditRemark,
            certificate.AuditRemark);
        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNotNull(certificate.AuditedAt);
    }

    [TestMethod]
    public async Task SubmitAudit_WhenRejectedAndManualAuditDisabled_ShouldAutoApprove()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Rejected,
            auditRemark: "证件照片不清晰",
            auditedByUserId: auditorUserId);

        await service.SubmitAuditAsync(
            ownerUserId,
            certificateId,
            await GetRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Approved,
            certificate.CertificateStatus);
        Assert.AreEqual(
            VehicleCertificateService.AutoApproveAuditRemark,
            certificate.AuditRemark);
        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNotNull(certificate.AuditedAt);
    }

    [TestMethod]
    public async Task SubmitAudit_WhenManualAuditEnabled_ShouldEnterPending()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType = VehicleCertificateType.VehicleLicense,
                CertificateNumber = "粤B123456"
            });

        dbContext.ChangeTracker.Clear();

        await service.SubmitAuditAsync(
            ownerUserId,
            certificateId,
            await GetRowVersionAsync(dbContext, certificateId));

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            certificate.CertificateStatus);
        Assert.IsNull(certificate.AuditRemark);
        Assert.IsNull(certificate.AuditedByUserId);
        Assert.IsNull(certificate.AuditedAt);
    }

    [TestMethod]
    public async Task GetToggleState_ShouldReflectConfigurationAndPendingCount()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherOwnerUserId = await CreateUserAsync(dbContext, "另一车主");
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var otherVehicleId = await CreateVehicleAsync(dbContext, otherOwnerUserId);

        // 当前版本待审核 ×2；历史版本待审核 ×1；未提交 ×1。
        await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Pending);
        await CreateCertificateDirectAsync(
            dbContext,
            otherVehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Pending);
        await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.MotorVehicleRegistrationCertificate,
            VehicleCertificateStatus.Pending,
            isCurrent: false);
        await CreateCertificateDirectAsync(
            dbContext,
            otherVehicleId,
            VehicleCertificateType.MotorVehicleRegistrationCertificate,
            VehicleCertificateStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);
        Assert.AreEqual(2, state.PendingCount);

        // 普通用户（无 VEHICLE_AUDIT）：可读取开关状态，待审核数量返回 0。
        var normalState = await service.GetToggleStateAsync(ownerUserId);
        Assert.IsFalse(normalState.ManualAuditEnabled);
        Assert.AreEqual(0, normalState.PendingCount);

        await SeedManualAuditAsync(dbContext, "true");
        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsTrue(state.ManualAuditEnabled);
        Assert.AreEqual(2, state.PendingCount);

        var config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "abc";
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);

        config = await dbContext.SystemConfigurations.SingleAsync();
        config.ConfigValue = "true";
        config.IsEnabled = false;
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        state = await service.GetToggleStateAsync(auditorUserId);
        Assert.IsFalse(state.ManualAuditEnabled);
    }

    [TestMethod]
    public async Task AutoApprovePending_ShouldApproveCurrentPendingAndWriteAuditLog()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherOwnerUserId = await CreateUserAsync(dbContext, "另一车主");
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var otherVehicleId = await CreateVehicleAsync(dbContext, otherOwnerUserId);

        var pendingId1 = await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Pending);
        var pendingId2 = await CreateCertificateDirectAsync(
            dbContext,
            otherVehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Pending);
        var historicalPendingId = await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.MotorVehicleRegistrationCertificate,
            VehicleCertificateStatus.Pending,
            isCurrent: false);
        var notSubmittedId = await CreateCertificateDirectAsync(
            dbContext,
            otherVehicleId,
            VehicleCertificateType.MotorVehicleRegistrationCertificate,
            VehicleCertificateStatus.NotSubmitted);
        var rejectedId = await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.RoadTransportCertificate,
            VehicleCertificateStatus.Rejected,
            auditRemark: "材料不清晰");

        var result = await service.AutoApprovePendingAsync(auditorUserId);

        Assert.AreEqual(2, result.ApprovedCount);

        dbContext.ChangeTracker.Clear();

        var approved = await dbContext.VehicleCertificates
            .Where(x => x.Id == pendingId1 || x.Id == pendingId2)
            .ToListAsync();

        Assert.IsTrue(approved.All(
            x => x.CertificateStatus == (byte)VehicleCertificateStatus.Approved
                && x.AuditRemark == VehicleCertificateService.AutoApproveAuditRemark
                && x.AuditedByUserId == null
                && x.AuditedAt != null));

        var historicalPending = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == historicalPendingId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            historicalPending.CertificateStatus);
        Assert.IsNull(historicalPending.AuditRemark);

        var notSubmitted = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == notSubmittedId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            notSubmitted.CertificateStatus);

        var rejected = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == rejectedId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Rejected,
            rejected.CertificateStatus);
        Assert.AreEqual("材料不清晰", rejected.AuditRemark);

        var auditLog = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode
                == AuditLogCodes.Actions.VehicleCertificateAuditAutoApprove);

        Assert.AreEqual(AuditActionResult.Success, auditLog.ActionResult);
        Assert.AreEqual(auditorUserId, auditLog.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Modules.Vehicle, auditLog.ModuleCode);
        StringAssert.Contains(auditLog.ActionSummary, "2");
    }

    [TestMethod]
    public async Task AutoApprovePending_WhenManualAuditEnabled_ShouldThrow()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);
        await SeedManualAuditAsync(dbContext, "true");

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var pendingId = await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Pending);

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(
            () => service.AutoApprovePendingAsync(auditorUserId));

        Assert.AreEqual("人工审核开关开启时不能批量自动通过。", exception.Message);

        dbContext.ChangeTracker.Clear();

        var certificate = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == pendingId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            certificate.CertificateStatus);

        Assert.AreEqual(
            0,
            await dbContext.AuditLogs.CountAsync(x => x.ActionCode
                == AuditLogCodes.Actions.VehicleCertificateAuditAutoApprove));
    }

    [TestMethod]
    public async Task AutoApprovePending_WithoutPermission_ShouldDenyAndWriteFailureAudit()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var normalUserId = await CreateUserAsync(dbContext, "无权限用户");
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var pendingId = await CreateCertificateDirectAsync(
            dbContext,
            vehicleId,
            VehicleCertificateType.VehicleLicense,
            VehicleCertificateStatus.Pending);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
            () => service.AutoApprovePendingAsync(normalUserId));

        var auditLog = await dbContext.AuditLogs
            .SingleAsync(x => x.ActionCode == AuditLogCodes.Actions.AccessDenied);

        Assert.AreEqual(AuditActionResult.Failure, auditLog.ActionResult);
        Assert.AreEqual(normalUserId, auditLog.ActorUserId);
        Assert.AreEqual(AuditLogCodes.Modules.Vehicle, auditLog.ModuleCode);
        StringAssert.Contains(auditLog.ActionSummary, "VEHICLE_AUDIT");

        var certificate = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == pendingId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            certificate.CertificateStatus);
    }
}
