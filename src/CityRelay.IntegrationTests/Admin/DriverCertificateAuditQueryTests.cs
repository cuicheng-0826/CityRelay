using CityRelay.Application.Admin.Models;
using CityRelay.Domain.Constants;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Admin;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Admin;

/// <summary>
/// 后台司机证件审核列表查询服务集成测试。
/// 覆盖权限判定与失败审计、司机姓名/手机号/证件状态/时间范围筛选、排序与分页校验。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DriverCertificateAuditQueryTests
{
    private static SecurityCryptoService CreateCrypto()
    {
        return new SecurityCryptoService(Options.Create(new SecurityOptions()));
    }

    private static AdminQueryService CreateService(CityRelayDbContext dbContext)
    {
        return new AdminQueryService(
            dbContext,
            RbacTestHelper.CreateAuditWriter(dbContext),
            CreateCrypto());
    }

    private static async Task<long> CreateUserWithPhoneAsync(
        CityRelayDbContext dbContext,
        string nickname,
        string phone)
    {
        var now = DateTime.UtcNow;
        var crypto = CreateCrypto();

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

        dbContext.UserIdentities.Add(new UserIdentity
        {
            UserId = user.Id,
            ProviderCode = "PHONE",
            ProviderAppScope = "CITYRELAY_WEB",
            IdentityValueCiphertext = crypto.EncryptSensitive(phone),
            IdentityValueHash = crypto.ComputeIdentityHmac(phone),
            IsVerified = true,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        });

        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<long> CreateDriverAsync(
        CityRelayDbContext dbContext,
        long userId,
        string driverName)
    {
        var now = DateTime.UtcNow;

        var driver = new Driver
        {
            DriverNo = Guid.NewGuid().ToString("N")[..12],
            UserId = userId,
            DriverName = driverName,
            DriverStatus = DriverStatus.Normal,
            AuditStatus = DriverAuditStatus.Approved,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        return driver.Id;
    }

    private static async Task<long> CreateCertificateAsync(
        CityRelayDbContext dbContext,
        long driverId,
        DriverCertificateType type,
        DriverCertificateStatus status,
        bool isCurrent = true,
        DateTime? updatedAt = null,
        string? auditRemark = null)
    {
        var now = updatedAt ?? DateTime.UtcNow;

        var certificate = new DriverCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            DriverId = driverId,
            CertificateType = type,
            IsCurrent = isCurrent,
            CertificateStatus = status,
            AuditRemark = auditRemark,
            AuditedByUserId = status is DriverCertificateStatus.Approved
                or DriverCertificateStatus.Rejected
                ? 1L
                : null,
            AuditedAt = status is DriverCertificateStatus.Approved
                or DriverCertificateStatus.Rejected
                ? now
                : null,
            IssueDate = new DateOnly(2026, 1, 1),
            ExpiryDate = new DateOnly(2030, 1, 1),
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.DriverCertificates.Add(certificate);
        await dbContext.SaveChangesAsync();

        return certificate.Id;
    }

    [TestMethod]
    public async Task Query_ShouldReturnCertificatesWithDriverInfoAndMaskedPhone()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var userId = await CreateUserWithPhoneAsync(dbContext, "司机王五", "13800138001");
        var driverId = await CreateDriverAsync(dbContext, userId, "王五");
        var pendingId = await CreateCertificateAsync(
            dbContext, driverId, DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending);
        var approvedId = await CreateCertificateAsync(
            dbContext, driverId, DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved, isCurrent: false,
            auditRemark: "证件有效");

        var page = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 20 });

        Assert.AreEqual(2, page.TotalCount);
        // 默认按 Id 倒序。
        Assert.AreEqual(approvedId, page.Items[0].Id);
        Assert.AreEqual(pendingId, page.Items[1].Id);

        var item = page.Items[1];
        Assert.AreEqual(driverId, item.DriverId);
        Assert.AreEqual(userId, item.DriverUserId);
        Assert.AreEqual("王五", item.DriverName);
        Assert.AreEqual("138****8001", item.MaskedPhone);
        Assert.IsFalse(item.MaskedPhone!.Contains("13800138001"));
        Assert.AreEqual(DriverCertificateType.IdentityCard, item.CertificateType);
        Assert.AreEqual(DriverCertificateStatus.Pending, item.CertificateStatus);
        Assert.IsTrue(item.IsCurrent);
        Assert.IsNull(item.AuditRemark);
        Assert.IsTrue(item.HasCertificateNumber is false);
        Assert.IsNotNull(item.RowVersion);
        Assert.IsTrue(item.RowVersion.Length > 0);
    }

    [TestMethod]
    public async Task Query_ByDriverName_ShouldFilterPartially()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var userA = await CreateUserWithPhoneAsync(dbContext, "用户A", "13800138002");
        var userB = await CreateUserWithPhoneAsync(dbContext, "用户B", "13800138003");
        var driverA = await CreateDriverAsync(dbContext, userA, "刘飒");
        var driverB = await CreateDriverAsync(dbContext, userB, "赵六");
        await CreateCertificateAsync(dbContext, driverA,
            DriverCertificateType.DrivingLicense, DriverCertificateStatus.Pending);
        await CreateCertificateAsync(dbContext, driverB,
            DriverCertificateType.DrivingLicense, DriverCertificateStatus.Pending);

        var page = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest
            {
                PageNumber = 1,
                PageSize = 20,
                DriverName = "刘"
            });

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual("刘飒", page.Items.Single().DriverName);
    }

    [TestMethod]
    public async Task Query_ByPhone_ShouldMatchExactViaHmac()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var userA = await CreateUserWithPhoneAsync(dbContext, "司机甲", "13800138004");
        var userB = await CreateUserWithPhoneAsync(dbContext, "司机乙", "13800138005");
        var driverA = await CreateDriverAsync(dbContext, userA, "司机甲");
        var driverB = await CreateDriverAsync(dbContext, userB, "司机乙");
        await CreateCertificateAsync(dbContext, driverA,
            DriverCertificateType.IdentityCard, DriverCertificateStatus.Pending);
        await CreateCertificateAsync(dbContext, driverB,
            DriverCertificateType.IdentityCard, DriverCertificateStatus.Pending);

        // 完整号码精确匹配。
        var page = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest
            {
                PageNumber = 1,
                PageSize = 20,
                Phone = "13800138004"
            });

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(driverA, page.Items.Single().DriverId);
        Assert.AreEqual("138****8004", page.Items.Single().MaskedPhone);

        // 手机号为密文存储，部分号码（非完整值）无法命中，返回空集。
        var partial = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest
            {
                PageNumber = 1,
                PageSize = 20,
                Phone = "138001"
            });

        Assert.AreEqual(0, partial.TotalCount);
    }

    [TestMethod]
    public async Task Query_ByStatus_ShouldFilter()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var userId = await CreateUserWithPhoneAsync(dbContext, "司机丙", "13800138006");
        var driverId = await CreateDriverAsync(dbContext, userId, "司机丙");
        await CreateCertificateAsync(dbContext, driverId,
            DriverCertificateType.IdentityCard, DriverCertificateStatus.Pending);
        await CreateCertificateAsync(dbContext, driverId,
            DriverCertificateType.DrivingLicense, DriverCertificateStatus.Approved);
        await CreateCertificateAsync(dbContext, driverId,
            DriverCertificateType.QualificationCertificate, DriverCertificateStatus.Rejected);

        var pending = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest
            {
                PageNumber = 1,
                PageSize = 20,
                CertificateStatus = DriverCertificateStatus.Pending
            });

        Assert.AreEqual(1, pending.TotalCount);
        Assert.AreEqual(DriverCertificateStatus.Pending, pending.Items.Single().CertificateStatus);

        var all = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 20 });

        Assert.AreEqual(3, all.TotalCount);
    }

    [TestMethod]
    public async Task Query_ByTimeRange_ShouldFilterOnUpdatedAt()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var userId = await CreateUserWithPhoneAsync(dbContext, "司机丁", "13800138007");
        var driverId = await CreateDriverAsync(dbContext, userId, "司机丁");
        var oldId = await CreateCertificateAsync(
            dbContext, driverId, DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Pending,
            updatedAt: new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc));
        var newId = await CreateCertificateAsync(
            dbContext, driverId, DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Pending,
            updatedAt: new DateTime(2027, 6, 1, 10, 0, 0, DateTimeKind.Utc));

        var page = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest
            {
                PageNumber = 1,
                PageSize = 20,
                UpdatedFrom = new DateTime(2027, 5, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedTo = new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc)
            });

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(newId, page.Items.Single().Id);
        Assert.AreNotEqual(oldId, page.Items.Single().Id);
    }

    [TestMethod]
    public async Task Query_WithoutPermission_ShouldThrowAndWriteAccessDeniedLog()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var userId = await CreateUserWithPhoneAsync(dbContext, "司机戊", "13800138008");
        var driverId = await CreateDriverAsync(dbContext, userId, "司机戊");
        var certificateId = await CreateCertificateAsync(dbContext, driverId,
            DriverCertificateType.IdentityCard, DriverCertificateStatus.Pending);

        var plainUserId = await RbacTestHelper.CreateUserAsync(
            dbContext, "普通用户", UserStatus.Normal);

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                plainUserId,
                new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 20 }));

        dbContext.ChangeTracker.Clear();

        var log = await dbContext.AuditLogs
            .Where(x => x.ActorUserId == plainUserId)
            .OrderByDescending(x => x.Id)
            .FirstAsync();

        Assert.AreEqual(AuditLogCodes.Modules.Driver, log.ModuleCode);
        Assert.AreEqual(AuditLogCodes.Actions.AccessDenied, log.ActionCode);
        Assert.AreEqual(AuditLogCodes.ResourceTypes.Driver, log.ResourceType);
        Assert.AreEqual(AuditActionResult.Failure, log.ActionResult);
        Assert.IsTrue(log.ActionSummary!.Contains("DRIVER_AUDIT"));
        Assert.IsTrue(log.ActionSummary.Contains("司机证件审核列表"));

        // 管理员查询不受影响。
        var page = await service.GetDriverCertificatesPageAsync(
            adminId,
            new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 20 });

        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(certificateId, page.Items.Single().Id);
    }

    [TestMethod]
    public async Task Query_WhenOperatorDisabled_ShouldThrowInvalidOperationException()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var disabledId = await RbacTestHelper.CreateAuditorAsync(
            dbContext, "禁用查询员", UserStatus.Disabled);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                disabledId,
                new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 20 }));
    }

    [TestMethod]
    public async Task Query_WithInvalidPaging_ShouldThrowArgumentOutOfRangeException()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                adminId,
                new AdminDriverCertificateQueryRequest { PageNumber = 0, PageSize = 20 }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                adminId,
                new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 0 }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                adminId,
                new AdminDriverCertificateQueryRequest { PageNumber = 1, PageSize = 101 }));
    }

    [TestMethod]
    public async Task Query_WithInvalidStatus_ShouldThrowArgumentOutOfRangeException()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                adminId,
                new AdminDriverCertificateQueryRequest
                {
                    PageNumber = 1,
                    PageSize = 20,
                    CertificateStatus = (DriverCertificateStatus)9
                }));
    }

    [TestMethod]
    public async Task Query_WithInvalidSortField_ShouldThrowArgumentException()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");

        await Assert.ThrowsExceptionAsync<ArgumentException>(async () =>
            await service.GetDriverCertificatesPageAsync(
                adminId,
                new AdminDriverCertificateQueryRequest
                {
                    PageNumber = 1,
                    PageSize = 20,
                    SortBy = "plateNumber"
                }));
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接，跳过集成测试。");
        }
    }
}
