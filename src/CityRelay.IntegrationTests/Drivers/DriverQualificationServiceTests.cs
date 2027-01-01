using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Services.Drivers;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Drivers;

/// <summary>
/// 司机报价资格判定服务集成测试（DB04）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class DriverQualificationServiceTests
{
    private static DriverQualificationService CreateService(
        CityRelayDbContext dbContext)
    {
        return new DriverQualificationService(dbContext);
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "司机资格测试用户",
        UserStatus userStatus = UserStatus.Normal)
    {
        var now = DateTime.UtcNow;

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = userStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        return user.Id;
    }

    private static async Task<long> CreateDriverAsync(
        CityRelayDbContext dbContext,
        long userId,
        DriverStatus driverStatus = DriverStatus.Normal,
        DriverAuditStatus auditStatus = DriverAuditStatus.Approved)
    {
        var now = DateTime.UtcNow;

        var driver = new Driver
        {
            DriverNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            DriverName = "张三",
            DriverStatus = driverStatus,
            AuditStatus = auditStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        return driver.Id;
    }

    private static async Task AddCertificateAsync(
        CityRelayDbContext dbContext,
        long driverId,
        DriverCertificateType certificateType,
        DriverCertificateStatus status,
        DateOnly? expiryDate)
    {
        var now = DateTime.UtcNow;

        var certificate = new DriverCertificate
        {
            CertificateNo = Guid.NewGuid().ToString("N"),
            DriverId = driverId,
            CertificateType = certificateType,
            IsCurrent = true,
            CertificateStatus = status,
            IssueDate = new DateOnly(2020, 1, 1),
            ExpiryDate = expiryDate,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.DriverCertificates.Add(certificate);
        await dbContext.SaveChangesAsync();
    }

    [TestMethod]
    public async Task Evaluate_WhenAllConditionsMet_ShouldBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1));

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsTrue(result.IsQualified);
        Assert.AreEqual(driverId, result.DriverId);
        Assert.AreEqual(0, result.FailedItems.Count);
    }

    [TestMethod]
    public async Task Evaluate_WhenDriverAuditNotApproved_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(
            dbContext,
            userId,
            DriverStatus.Normal,
            DriverAuditStatus.Pending);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsTrue(result.FailedItems.Contains("司机资料审核通过"));
    }

    [TestMethod]
    public async Task Evaluate_WhenDriverDisabled_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(
            dbContext,
            userId,
            DriverStatus.Disabled,
            DriverAuditStatus.Approved);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsTrue(result.FailedItems.Contains("司机状态正常"));
    }

    [TestMethod]
    public async Task Evaluate_WhenDriverCancelled_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(
            dbContext,
            userId,
            DriverStatus.Cancelled,
            DriverAuditStatus.Approved);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.AreEqual(driverId, result.DriverId);
        Assert.IsTrue(result.FailedItems.Contains("司机状态正常"));
    }

    [TestMethod]
    public async Task Evaluate_WhenDriverReregistered_ShouldUseLatestProfile()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);

        // 旧档案已注销且曾有有效证件。
        var cancelledDriverId = await CreateDriverAsync(
            dbContext,
            userId,
            DriverStatus.Cancelled,
            DriverAuditStatus.Approved);

        await AddCertificateAsync(
            dbContext,
            cancelledDriverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        // 重建的新档案未提交审核、无证件。
        var newDriverId = await CreateDriverAsync(
            dbContext,
            userId,
            DriverStatus.Normal,
            DriverAuditStatus.NotSubmitted);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.AreEqual(newDriverId, result.DriverId);
        Assert.IsTrue(result.FailedItems.Contains("司机资料审核通过"));
        Assert.IsTrue(result.FailedItems.Contains("必要证件有效"));
    }

    [TestMethod]
    public async Task Evaluate_WhenCertificatePending_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        // 驾驶证已提交但尚未审核通过。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Pending,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsTrue(result.FailedItems.Contains("必要证件有效"));
    }

    [TestMethod]
    public async Task Evaluate_WhenCertificateExpired_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        // 驾驶证已过期。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1));

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsTrue(result.FailedItems.Contains("必要证件有效"));
    }

    [TestMethod]
    public async Task Evaluate_WhenRequiredCertificateMissing_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        // 只有身份证，缺少驾驶证。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsTrue(result.FailedItems.Contains("必要证件有效"));
    }

    [TestMethod]
    public async Task Evaluate_WhenNoDriverProfile_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsNull(result.DriverId);
        Assert.IsTrue(result.FailedItems.Contains("已建立司机档案"));
    }

    [TestMethod]
    public async Task Evaluate_WhenUserDisabled_ShouldNotBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(
            dbContext,
            "已禁用用户",
            UserStatus.Disabled);

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);
        Assert.IsTrue(result.FailedItems.Contains("用户账户正常"));
    }

    /// <summary>
    /// 已确认语义：一期资格必备证件为身份证 + 驾驶证，
    /// 从业资格证不是必备项，缺少它不得影响资格结论。
    /// </summary>
    [TestMethod]
    public async Task Evaluate_WithoutQualificationCertificate_ShouldBeQualified()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        // 只提供必备证件，未提供从业资格证。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsTrue(result.IsQualified);
        Assert.AreEqual(0, result.FailedItems.Count);
    }

    /// <summary>
    /// 已确认语义：从业资格证虽非必备项，但未审核通过时
    /// 也不得被当作有效证件参与判定。
    /// </summary>
    [TestMethod]
    public async Task Evaluate_WhenQualificationCertificatePending_ShouldNotAffectResult()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Approved,
            null);

        // 从业资格证未审核通过，属于非必备项，不应影响资格结论。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.QualificationCertificate,
            DriverCertificateStatus.Pending,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsTrue(result.IsQualified);
        Assert.AreEqual(0, result.FailedItems.Count);
    }

    /// <summary>
    /// 资格不满足时，每个未通过检查项 MUST 返回未满足原因与补充指引，
    /// 指引指向可完成补足操作的具体页面。
    /// </summary>
    [TestMethod]
    public async Task Evaluate_WhenUnqualified_ShouldReturnGuidanceForEachFailedCheck()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(
            dbContext,
            userId,
            DriverStatus.Normal,
            DriverAuditStatus.Pending);

        // 只提供身份证，缺少驾驶证。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        Assert.IsFalse(result.IsQualified);

        var auditCheck = result.Checks.Single(x => x.Code == "DriverAuditStatus");
        Assert.IsFalse(auditCheck.Passed);
        Assert.AreEqual("司机资料尚未审核通过。", auditCheck.Message);
        Assert.AreEqual(
            "请完善司机资料并提交审核，等待管理员审核通过。",
            auditCheck.Guidance);

        var certificateCheck = result.Checks.Single(x => x.Code == "Certificates");
        Assert.IsFalse(certificateCheck.Passed);
        Assert.AreEqual(
            "缺少有效证件：驾驶证。",
            certificateCheck.Message);
        Assert.IsTrue(certificateCheck.Guidance!.Contains("司机证件"));
        Assert.IsTrue(certificateCheck.Guidance.Contains("登记驾驶证"));
    }

    /// <summary>
    /// 证件未审核通过或已过期时，指引必须区分待审核、已拒绝与已过期三种处置。
    /// </summary>
    [TestMethod]
    public async Task Evaluate_WhenCertificateRejected_ShouldGuideRenewalActions()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var userId = await CreateUserAsync(dbContext);
        var driverId = await CreateDriverAsync(dbContext, userId);

        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            DriverCertificateStatus.Approved,
            null);

        // 驾驶证被拒绝。
        await AddCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            DriverCertificateStatus.Rejected,
            null);

        dbContext.ChangeTracker.Clear();

        var result = await service.EvaluateAsync(userId);

        var certificateCheck = result.Checks.Single(x => x.Code == "Certificates");

        Assert.IsFalse(result.IsQualified);
        Assert.AreEqual(
            "缺少有效证件：驾驶证未审核通过或已过期。",
            certificateCheck.Message);
        StringAssert.Contains(
            certificateCheck.Guidance,
            "查看驾驶证");
        StringAssert.Contains(
            certificateCheck.Guidance,
            "已拒绝请修改后重新提交");
        StringAssert.Contains(
            certificateCheck.Guidance,
            "已过期请换发后重新提交审核");
    }
}
