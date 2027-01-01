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
/// 车辆证件审核链路集成测试：
/// 提交审核、审核通过/拒绝、权限拒绝与失败审计、并发与历史版本校验、待审核分页、
/// 以及拒绝后修改清空审核信息。
/// </summary>
[TestClass]
[DoNotParallelize]
public class VehicleCertificateAuditTests
{
    private static SqlServerTestDatabase? _database;

    [ClassInitialize]
    public static async Task ClassInitialize(TestContext context)
    {
        if (SqlServerTestDatabase.IsConfigured)
        {
            _database = await SqlServerTestDatabase.CreateAsync();
        }
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        if (_database is not null)
        {
            await _database.DisposeAsync();
            _database = null;
        }
    }

    [TestMethod]
    public async Task SubmitAudit_WhenNotSubmitted_ShouldTransitionToPending()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);
        await EnsureManualAuditEnabledAsync(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.SubmitAuditAsync(
            ownerUserId, certificateId, rowVersion);
        dbContext.ChangeTracker.Clear();

        var pending = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            pending.CertificateStatus);
        Assert.IsNull(pending.AuditedByUserId);
        Assert.IsNull(pending.AuditedAt);
        Assert.IsNull(pending.AuditRemark);
    }

    [TestMethod]
    public async Task SubmitAudit_WhenRejected_ShouldTransitionToPendingAndClearAuditInfo()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var reviewRowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.RejectAsync(
            auditorUserId,
            certificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = reviewRowVersion,
                AuditRemark = "证件照片不清晰"
            });
        dbContext.ChangeTracker.Clear();

        var rejected = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Rejected,
            rejected.CertificateStatus);
        Assert.AreEqual(auditorUserId, rejected.AuditedByUserId);

        // 被拒绝后重新提交：状态回到待审核，并清空上一次审核信息。
        var resubmitRowVersion = await GetRowVersionAsync(
            dbContext, certificateId);

        await service.SubmitAuditAsync(
            ownerUserId, certificateId, resubmitRowVersion);
        dbContext.ChangeTracker.Clear();

        var resubmitted = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            resubmitted.CertificateStatus);
        Assert.IsNull(resubmitted.AuditRemark);
        Assert.IsNull(resubmitted.AuditedByUserId);
        Assert.IsNull(resubmitted.AuditedAt);
    }

    [TestMethod]
    public async Task SubmitAudit_ByOtherUser_ShouldThrowKeyNotFoundException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var otherUserId = await CreateUserAsync(dbContext, "其他用户");
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.SubmitAuditAsync(otherUserId, certificateId, rowVersion));
    }

    [TestMethod]
    public async Task SubmitAudit_WhenApproved_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var reviewRowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.ApproveAsync(
            auditorUserId,
            certificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = reviewRowVersion
            });
        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.SubmitAuditAsync(ownerUserId, certificateId, rowVersion));
    }

    [TestMethod]
    public async Task SubmitAudit_WhenHistoricalVersion_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var reviewRowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        await service.ApproveAsync(
            auditorUserId,
            certificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = reviewRowVersion
            });
        dbContext.ChangeTracker.Clear();

        // 已通过证件换发，原证件成为历史版本。
        await service.CreateNewVersionAsync(
            ownerUserId,
            certificateId,
            new CreateVehicleCertificateRequest
            {
                CertificateType = VehicleCertificateType.VehicleLicense,
                CertificateNumber = "粤B654321"
            });
        dbContext.ChangeTracker.Clear();

        var historicalRowVersion = await GetRowVersionAsync(
            dbContext, certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.SubmitAuditAsync(
                ownerUserId, certificateId, historicalRowVersion));
    }

    [TestMethod]
    public async Task SubmitAudit_WhenRowVersionStale_ShouldThrowDbUpdateConcurrencyException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        var staleRowVersion = await GetRowVersionAsync(
            dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        var updateRowVersion = await GetRowVersionAsync(
            dbContext, certificateId);

        await service.UpdateAsync(
            ownerUserId,
            certificateId,
            new UpdateVehicleCertificateRequest
            {
                CertificateNumber = "粤B000001",
                RowVersion = updateRowVersion
            });
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(() =>
            service.SubmitAuditAsync(
                ownerUserId, certificateId, staleRowVersion));
    }

    [TestMethod]
    public async Task SubmitAudit_WhenVehicleDisabled_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        var vehicle = await dbContext.Vehicles
            .SingleAsync(x => x.Id == vehicleId);
        vehicle.VehicleStatus = VehicleStatus.Disabled;
        vehicle.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.SubmitAuditAsync(ownerUserId, certificateId, rowVersion));
    }

    [TestMethod]
    public async Task SubmitAudit_WhenRowVersionInvalid_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.SubmitAuditAsync(
                ownerUserId, certificateId, new byte[] { 1, 2, 3 }));
    }

    [TestMethod]
    public async Task Approve_WhenPending_ShouldRecordAuditorAndRemark()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.ApproveAsync(
            auditorUserId,
            certificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = rowVersion,
                AuditRemark = "  证件有效  "
            });
        dbContext.ChangeTracker.Clear();

        var approved = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Approved,
            approved.CertificateStatus);
        Assert.AreEqual(auditorUserId, approved.AuditedByUserId);
        Assert.IsNotNull(approved.AuditedAt);
        Assert.AreEqual("证件有效", approved.AuditRemark);
    }

    [TestMethod]
    public async Task Reject_WhenPending_ShouldRecordRejectedAndRemark()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.RejectAsync(
            auditorUserId,
            certificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = rowVersion,
                AuditRemark = "证件已过期"
            });
        dbContext.ChangeTracker.Clear();

        var rejected = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Rejected,
            rejected.CertificateStatus);
        Assert.AreEqual(auditorUserId, rejected.AuditedByUserId);
        Assert.IsNotNull(rejected.AuditedAt);
        Assert.AreEqual("证件已过期", rejected.AuditRemark);
    }

    [TestMethod]
    public async Task Reject_WithoutRemark_ShouldThrowArgumentException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.RejectAsync(
                auditorUserId,
                certificateId,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = rowVersion,
                    AuditRemark = "   "
                }));
    }

    [TestMethod]
    public async Task Review_WhenNotPending_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                auditorUserId,
                certificateId,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Review_WhenHistoricalVersion_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);
        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.CreateNewVersionAsync(
            ownerUserId,
            certificateId,
            new CreateVehicleCertificateRequest
            {
                CertificateType = VehicleCertificateType.VehicleLicense,
                CertificateNumber = "粤B765432"
            });
        dbContext.ChangeTracker.Clear();

        var historical = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                auditorUserId,
                certificateId,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = historical.RowVersion
                }));
    }

    [TestMethod]
    public async Task Review_WhenRowVersionStale_ShouldThrowDbUpdateConcurrencyException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var staleRowVersion = await GetRowVersionAsync(
            dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        // 模拟并发修改：直接更新该行使 RowVersion 递增，状态仍保持待审核。
        var certificate = await dbContext.VehicleCertificates
            .SingleAsync(x => x.Id == certificateId);
        certificate.UpdatedAt = certificate.UpdatedAt.AddSeconds(1);
        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<DbUpdateConcurrencyException>(() =>
            service.RejectAsync(
                auditorUserId,
                certificateId,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = staleRowVersion,
                    AuditRemark = "使用过期版本审核"
                }));

        var current = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            current.CertificateStatus);
    }

    [TestMethod]
    public async Task Review_WhenCertificateMissing_ShouldThrowKeyNotFoundException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);

        await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.ApproveAsync(
                auditorUserId,
                987654321L,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = new byte[8]
                }));
    }

    [TestMethod]
    public async Task Review_WithoutVehicleAuditPermission_ShouldThrowAndWriteAccessDeniedLog()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var normalUserId = await CreateUserAsync(dbContext, "无审核权限用户");
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.ApproveAsync(
                normalUserId,
                certificateId,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = rowVersion
                }));

        await using var verifyDb = CreateDbContext();

        var log = await verifyDb.AuditLogs
            .AsNoTracking()
            .Where(x =>
                x.ActorUserId == normalUserId &&
                x.ModuleCode == AuditLogCodes.Modules.Vehicle &&
                x.ActionCode == AuditLogCodes.Actions.AccessDenied)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync();

        Assert.IsNotNull(log);
        Assert.AreEqual(AuditActionResult.Failure, log.ActionResult);
        Assert.AreEqual(
            AuditLogCodes.ResourceTypes.Vehicle,
            log.ResourceType);
        Assert.AreEqual(certificateId.ToString(), log.ResourceId);
        StringAssert.Contains(log.ActionSummary, "VEHICLE_AUDIT");

        // 证书保持待审核状态。
        var certificate = await verifyDb.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);
        Assert.AreEqual(
            (byte)VehicleCertificateStatus.Pending,
            certificate.CertificateStatus);
    }

    [TestMethod]
    public async Task Review_WhenAuditorDisabled_ShouldThrowInvalidOperationException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var disabledAuditorId = await RbacTestHelper.CreateAuditorAsync(
            dbContext,
            "禁用审核员",
            UserStatus.Disabled);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.ApproveAsync(
                disabledAuditorId,
                certificateId,
                new ReviewVehicleCertificateRequest
                {
                    RowVersion = rowVersion
                }));
    }

    [TestMethod]
    public async Task Update_WhenRejected_ShouldClearAuditInfo()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);
        var certificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);

        await SubmitAsync(dbContext, service, ownerUserId, certificateId);

        var reviewRowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.RejectAsync(
            auditorUserId,
            certificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = reviewRowVersion,
                AuditRemark = "证件信息有误"
            });
        dbContext.ChangeTracker.Clear();

        var updateRowVersion = await GetRowVersionAsync(dbContext, certificateId);

        await service.UpdateAsync(
            ownerUserId,
            certificateId,
            new UpdateVehicleCertificateRequest
            {
                CertificateNumber = "粤B999999",
                IssueDate = new DateOnly(2026, 1, 1),
                ExpiryDate = new DateOnly(2028, 1, 1),
                RowVersion = updateRowVersion
            });
        dbContext.ChangeTracker.Clear();

        var updated = await dbContext.VehicleCertificates
            .AsNoTracking()
            .SingleAsync(x => x.Id == certificateId);

        Assert.AreEqual(
            (byte)VehicleCertificateStatus.NotSubmitted,
            updated.CertificateStatus);
        Assert.IsNull(updated.AuditRemark);
        Assert.IsNull(updated.AuditedByUserId);
        Assert.IsNull(updated.AuditedAt);
    }

    [TestMethod]
    public async Task GetPendingPage_ShouldReturnCurrentPendingCertificatesWithVehicleInfo()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        var ownerUserId = await CreateUserAsync(dbContext);
        var auditorUserId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var vehicleId = await CreateVehicleAsync(dbContext, ownerUserId);

        var pendingCertificateId = await CreateCertificateAsync(
            service, ownerUserId, vehicleId);
        var approvedCertificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType =
                    VehicleCertificateType.MotorVehicleRegistrationCertificate,
                CertificateNumber = "粤B888888"
            });

        var notSubmittedCertificateId = await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType = VehicleCertificateType.InsuranceCertificate,
                CertificateNumber = "粤B777777"
            });

        await SubmitAsync(
            dbContext, service, ownerUserId, pendingCertificateId);

        var approvedRowVersion = await GetRowVersionAsync(
            dbContext, approvedCertificateId);
        dbContext.ChangeTracker.Clear();

        await SubmitAsync(
            dbContext, service, ownerUserId, approvedCertificateId);

        var approveRowVersion = await GetRowVersionAsync(
            dbContext, approvedCertificateId);
        dbContext.ChangeTracker.Clear();

        await service.ApproveAsync(
            auditorUserId,
            approvedCertificateId,
            new ReviewVehicleCertificateRequest
            {
                RowVersion = approveRowVersion
            });
        dbContext.ChangeTracker.Clear();

        var page = await service.GetPendingPageAsync(
            auditorUserId, 1, 100);

        var item = page.Items.SingleOrDefault(
            x => x.Id == pendingCertificateId);

        Assert.IsNotNull(item);
        Assert.AreEqual(pendingCertificateId, item.Id);
        Assert.AreEqual(vehicleId, item.VehicleId);
        Assert.AreEqual(ownerUserId, item.OwnerUserId);
        Assert.AreEqual(VehicleCertificateType.VehicleLicense, item.CertificateType);
        Assert.AreEqual(
            VehicleCertificateStatus.Pending,
            item.CertificateStatus);
        Assert.IsTrue(item.HasCertificateNumber);
        Assert.IsFalse(string.IsNullOrWhiteSpace(item.PlateNumber));
        Assert.IsFalse(string.IsNullOrWhiteSpace(item.VehicleNo));
        Assert.IsTrue(item.RowVersion.Length > 0);
        Assert.IsFalse(page.Items.Any(x => x.Id == notSubmittedCertificateId));
        Assert.IsFalse(page.Items.Any(x => x.Id == approvedCertificateId));
        Assert.IsTrue(page.TotalCount >= 1);
    }

    [TestMethod]
    public async Task GetPendingPage_WithoutVehicleAuditPermission_ShouldThrowUnauthorizedAccessException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);
        var normalUserId = await CreateUserAsync(dbContext, "无权限查询用户");

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetPendingPageAsync(normalUserId, 1, 20));
    }

    [TestMethod]
    public async Task GetPendingPage_WithInvalidPaging_ShouldThrowArgumentOutOfRangeException()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var dbContext = CreateDbContext();
        var service = CreateService(dbContext);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetPendingPageAsync(1, 0, 20));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetPendingPageAsync(1, 1, 0));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetPendingPageAsync(1, 1, 101));
    }

    // =========================================================
    // 测试辅助方法
    // =========================================================

    private static CityRelayDbContext CreateDbContext()
    {
        return GetDatabase().CreateDbContext();
    }

    private static SqlServerTestDatabase GetDatabase()
    {
        if (_database is null)
        {
            Assert.Inconclusive(
                "未启用 SQL Server 集成测试。" +
                "请配置 CITYRELAY_TEST_SQLSERVER，" +
                "并设置 CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1。");
        }

        return _database!;
    }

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

    /// <summary>
    /// 显式开启车辆证件人工审核开关（true），使提交流程进入待审核，
    /// 供依赖待审核态的既有审核链路测试使用。
    /// </summary>
    private static async Task EnsureManualAuditEnabledAsync(
        CityRelayDbContext dbContext)
    {
        var now = DateTime.UtcNow;
        var config = await dbContext.SystemConfigurations
            .SingleOrDefaultAsync(
                x => x.ConfigKey == SystemConfigurationReader
                    .VehicleCertificateManualAuditKey);

        if (config is null)
        {
            dbContext.SystemConfigurations.Add(new SystemConfiguration
            {
                ConfigKey = SystemConfigurationReader
                    .VehicleCertificateManualAuditKey,
                ConfigValue = "true",
                ConfigGroup = "AUDIT",
                ConfigDescription = "车辆证件人工审核开关",
                IsEnabled = true,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        else
        {
            config.ConfigValue = "true";
            config.IsEnabled = true;
            config.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync();
        dbContext.ChangeTracker.Clear();
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "车辆证件审核测试用户")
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

    private static async Task<long> CreateCertificateAsync(
        VehicleCertificateService service,
        long ownerUserId,
        long vehicleId)
    {
        return await service.CreateAsync(
            ownerUserId,
            vehicleId,
            new CreateVehicleCertificateRequest
            {
                CertificateType = VehicleCertificateType.VehicleLicense,
                CertificateNumber = "粤B123456",
                IssueDate = new DateOnly(2026, 1, 1),
                ExpiryDate = new DateOnly(2028, 1, 1)
            });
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

    private static async Task SubmitAsync(
        CityRelayDbContext dbContext,
        VehicleCertificateService service,
        long ownerUserId,
        long certificateId)
    {
        await EnsureManualAuditEnabledAsync(dbContext);

        var rowVersion = await GetRowVersionAsync(dbContext, certificateId);
        dbContext.ChangeTracker.Clear();

        await service.SubmitAuditAsync(
            ownerUserId, certificateId, rowVersion);
        dbContext.ChangeTracker.Clear();
    }
}
