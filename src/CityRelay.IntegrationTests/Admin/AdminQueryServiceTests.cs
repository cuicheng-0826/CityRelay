using System.Reflection;
using CityRelay.Application.Admin.Models;
using CityRelay.Application.Deals.Models;
using CityRelay.Domain.Entities.Drivers;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Admin;
using CityRelay.IntegrationTests.Deals;
using CityRelay.IntegrationTests.Freights;
using CityRelay.IntegrationTests.Infrastructure;
using CityRelay.IntegrationTests.Rbac;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Admin;

/// <summary>
/// 平台后台数据列表查询服务集成测试。
/// 覆盖用户列表、司机列表、订单（成交记录）列表的权限判定、筛选、检索、排序与分页。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class AdminQueryServiceTests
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

    private static async Task<long> CreateUserWithIdentityAsync(
        CityRelayDbContext dbContext,
        string nickname,
        string providerCode,
        string identityValue,
        UserStatus status = UserStatus.Normal)
    {
        var now = DateTime.UtcNow;
        var crypto = CreateCrypto();

        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = status,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        dbContext.UserIdentities.Add(new UserIdentity
        {
            UserId = user.Id,
            ProviderCode = providerCode,
            ProviderAppScope = "CITYRELAY_WEB",
            IdentityValueCiphertext = crypto.EncryptSensitive(identityValue),
            IdentityValueHash = crypto.ComputeIdentityHmac(identityValue),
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
        string driverNo,
        string driverName,
        DriverStatus driverStatus = DriverStatus.Normal,
        DriverAuditStatus auditStatus = DriverAuditStatus.NotSubmitted,
        DateTime? updatedAt = null)
    {
        var now = DateTime.UtcNow;

        var driver = new Driver
        {
            DriverNo = driverNo,
            UserId = userId,
            DriverName = driverName,
            DriverStatus = driverStatus,
            AuditStatus = auditStatus,
            CreatedAt = now,
            UpdatedAt = updatedAt ?? now
        };

        dbContext.Drivers.Add(driver);
        await dbContext.SaveChangesAsync();

        return driver.Id;
    }

    [TestMethod]
    public async Task GetUsersPage_AsAdmin_ShouldReturnUsersWithRolesAndMaskedIdentities()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext, "平台管理员");
        var phoneUserId = await CreateUserWithIdentityAsync(
            dbContext, "货主张三", "PHONE", "13911112222");
        var emailUserId = await CreateUserWithIdentityAsync(
            dbContext, "司机李四", "EMAIL", "alice@example.com");

        var page = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest { PageNumber = 1, PageSize = 20 });

        Assert.AreEqual(3, page.TotalCount);
        Assert.AreEqual(3, page.Items.Count);
        // 默认按 Id 倒序。
        Assert.AreEqual(emailUserId, page.Items[0].Id);
        Assert.AreEqual(phoneUserId, page.Items[1].Id);
        Assert.AreEqual(adminId, page.Items[2].Id);

        var phoneItem = page.Items.Single(x => x.Id == phoneUserId);
        Assert.AreEqual("货主张三", phoneItem.Nickname);
        Assert.AreEqual(UserStatus.Normal, phoneItem.UserStatus);
        Assert.AreEqual(1, phoneItem.Identities.Count);
        Assert.AreEqual("PHONE", phoneItem.Identities[0].ProviderCode);
        Assert.AreEqual("139****2222", phoneItem.Identities[0].MaskedValue);
        Assert.IsTrue(phoneItem.Identities[0].IsVerified);
        Assert.IsFalse(phoneItem.Identities[0].MaskedValue.Contains("13911112222"));
        Assert.AreEqual(0, phoneItem.RoleCodes.Count);

        var emailItem = page.Items.Single(x => x.Id == emailUserId);
        Assert.AreEqual(1, emailItem.Identities.Count);
        Assert.AreEqual("a***@example.com", emailItem.Identities[0].MaskedValue);

        var adminItem = page.Items.Single(x => x.Id == adminId);
        Assert.IsTrue(adminItem.RoleCodes.Contains("PLATFORM_ADMIN"));
    }

    [TestMethod]
    public async Task GetUsersPage_ShouldFilterByKeywordIdentityAndStatus()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var zhangId = await CreateUserWithIdentityAsync(
            dbContext, "张三", "PHONE", "13933334444");
        var liId = await CreateUserWithIdentityAsync(
            dbContext, "李四", "PHONE", "13955556666", UserStatus.Disabled);
        await CreateUserWithIdentityAsync(dbContext, "王五", "PHONE", "13977778888");

        // 关键字匹配昵称。
        var byNickname = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest { Keyword = "张" });
        Assert.AreEqual(1, byNickname.TotalCount);
        Assert.AreEqual(zhangId, byNickname.Items[0].Id);

        // 关键字按完整手机号 HMAC 精确检索。
        var byPhone = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest { Keyword = "13955556666" });
        Assert.AreEqual(1, byPhone.TotalCount);
        Assert.AreEqual(liId, byPhone.Items[0].Id);

        // 不完整的手机号片段不命中身份。
        var byPartialPhone = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest { Keyword = "1395555" });
        Assert.AreEqual(0, byPartialPhone.TotalCount);

        // 账户状态筛选。
        var disabled = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest { UserStatus = UserStatus.Disabled });
        Assert.AreEqual(1, disabled.TotalCount);
        Assert.AreEqual(liId, disabled.Items[0].Id);
    }

    [TestMethod]
    public async Task GetUsersPage_ShouldSortAndValidateParameters()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        await CreateUserWithIdentityAsync(dbContext, "乙用户", "PHONE", "13900000001");
        await CreateUserWithIdentityAsync(dbContext, "甲用户", "PHONE", "13900000002");

        var asc = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest
            {
                SortBy = "nickname",
                SortOrder = "asc"
            });
        var ascNicknames = asc.Items.Select(x => x.Nickname).ToList();
        var expectedAsc = ascNicknames.OrderBy(x => x, StringComparer.Ordinal).ToList();
        CollectionAssert.AreEqual(expectedAsc, ascNicknames);

        var desc = await service.GetUsersPageAsync(
            adminId,
            new AdminUserQueryRequest
            {
                SortBy = "nickname",
                SortOrder = "desc"
            });
        var descNicknames = desc.Items.Select(x => x.Nickname).ToList();
        var expectedDesc = descNicknames.OrderByDescending(x => x, StringComparer.Ordinal).ToList();
        CollectionAssert.AreEqual(expectedDesc, descNicknames);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.GetUsersPageAsync(
                adminId,
                new AdminUserQueryRequest { SortBy = "passwordHash" }));

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.GetUsersPageAsync(
                adminId,
                new AdminUserQueryRequest { SortOrder = "up" }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetUsersPageAsync(
                adminId,
                new AdminUserQueryRequest { PageSize = 0 }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetUsersPageAsync(
                adminId,
                new AdminUserQueryRequest { PageNumber = 0 }));
    }

    [TestMethod]
    public async Task GetUsersPage_WhenOperatorLacksPermission_ShouldBeDeniedAndWriteFailureAudit()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetUsersPageAsync(
                auditorId,
                new AdminUserQueryRequest()));

        await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetUsersPageAsync(
                normalUserId,
                new AdminUserQueryRequest()));

        var audits = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(x =>
                x.ModuleCode == "RBAC"
                && x.ActionCode == "ACCESS_DENIED"
                && x.ResourceType == "USER")
            .ToListAsync();

        Assert.IsTrue(audits.Count >= 2);
        Assert.IsTrue(audits.All(x => x.ActionResult == AuditActionResult.Failure));
        Assert.IsTrue(audits.Any(x => x.ActorUserId == auditorId));
        Assert.IsTrue(audits.Any(x => x.ActorUserId == normalUserId));

        var disabledAdminId = await RbacTestHelper.CreateAdminAsync(
            dbContext, "禁用管理员", UserStatus.Disabled);

        var exception = await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.GetUsersPageAsync(
                disabledAdminId,
                new AdminUserQueryRequest()));

        Assert.AreEqual("操作人账户不可用。", exception.Message);
    }

    [TestMethod]
    public async Task GetDriversPage_ShouldReturnAllProfilesWithFiltersAndPaging()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var user1 = await RbacTestHelper.CreateUserAsync(dbContext, "用户甲");
        var user2 = await RbacTestHelper.CreateUserAsync(dbContext, "用户乙");
        var user3 = await RbacTestHelper.CreateUserAsync(dbContext, "用户丙");

        var driver1 = await CreateDriverAsync(
            dbContext, user1, "D0001", "司机甲",
            DriverStatus.Normal, DriverAuditStatus.Approved);
        var driver2 = await CreateDriverAsync(
            dbContext, user2, "D0002", "司机乙",
            DriverStatus.Disabled, DriverAuditStatus.Pending);
        var driver3 = await CreateDriverAsync(
            dbContext, user3, "D0003", "司机丙",
            DriverStatus.Cancelled, DriverAuditStatus.NotSubmitted);

        // 全量返回（含已注销），默认按 Id 倒序。
        var all = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { PageSize = 20 });

        Assert.AreEqual(3, all.TotalCount);
        Assert.AreEqual(driver3, all.Items[0].Id);
        Assert.AreEqual(driver1, all.Items[2].Id);
        Assert.IsTrue(all.Items.All(x => x.RowVersion.Length > 0));

        var item2 = all.Items.Single(x => x.Id == driver2);
        Assert.AreEqual(user2, item2.UserId);
        Assert.AreEqual("用户乙", item2.UserNickname);
        Assert.AreEqual("司机乙", item2.DriverName);
        Assert.AreEqual(DriverStatus.Disabled, item2.DriverStatus);
        Assert.AreEqual(DriverAuditStatus.Pending, item2.AuditStatus);
        Assert.IsFalse(string.IsNullOrWhiteSpace(item2.UserNo));

        // 按司机状态筛选。
        var cancelled = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { DriverStatus = DriverStatus.Cancelled });
        Assert.AreEqual(1, cancelled.TotalCount);
        Assert.AreEqual(driver3, cancelled.Items[0].Id);

        // 按审核状态筛选。
        var pending = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { AuditStatus = DriverAuditStatus.Pending });
        Assert.AreEqual(1, pending.TotalCount);
        Assert.AreEqual(driver2, pending.Items[0].Id);

        // 关键字匹配司机编号、司机姓名与所属用户昵称。
        var byDriverNo = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { Keyword = "D0001" });
        Assert.AreEqual(1, byDriverNo.TotalCount);
        Assert.AreEqual(driver1, byDriverNo.Items[0].Id);

        var byDriverName = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { Keyword = "司机丙" });
        Assert.AreEqual(1, byDriverName.TotalCount);
        Assert.AreEqual(driver3, byDriverName.Items[0].Id);

        var byUserNickname = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { Keyword = "用户乙" });
        Assert.AreEqual(1, byUserNickname.TotalCount);
        Assert.AreEqual(driver2, byUserNickname.Items[0].Id);

        // 分页。
        var page1 = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { PageNumber = 1, PageSize = 2 });
        Assert.AreEqual(3, page1.TotalCount);
        Assert.AreEqual(2, page1.Items.Count);

        var page2 = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest { PageNumber = 2, PageSize = 2 });
        Assert.AreEqual(1, page2.Items.Count);
        Assert.AreEqual(driver1, page2.Items[0].Id);
    }

    [TestMethod]
    public async Task GetDriversPage_ShouldSortByUpdatedAt()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var user1 = await RbacTestHelper.CreateUserAsync(dbContext, "排序用户一");
        var user2 = await RbacTestHelper.CreateUserAsync(dbContext, "排序用户二");

        var baseTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var older = await CreateDriverAsync(
            dbContext, user1, "DS0001", "早更新司机",
            updatedAt: baseTime.AddHours(1));
        var newer = await CreateDriverAsync(
            dbContext, user2, "DS0002", "晚更新司机",
            updatedAt: baseTime.AddHours(2));

        var asc = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest
            {
                SortBy = "updatedAt",
                SortOrder = "asc"
            });
        Assert.AreEqual(older, asc.Items[0].Id);
        Assert.AreEqual(newer, asc.Items[1].Id);

        var desc = await service.GetDriversPageAsync(
            adminId,
            new AdminDriverQueryRequest
            {
                SortBy = "updatedAt",
                SortOrder = "desc"
            });
        Assert.AreEqual(newer, desc.Items[0].Id);
        Assert.AreEqual(older, desc.Items[1].Id);

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.GetDriversPageAsync(
                adminId,
                new AdminDriverQueryRequest { SortBy = "unknown" }));
    }

    [TestMethod]
    public async Task GetDriversPage_ShouldAllowAuditorAndDenyNormalUser()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var driverUserId = await RbacTestHelper.CreateUserAsync(dbContext, "司机用户");
        var driverId = await CreateDriverAsync(
            dbContext, driverUserId, "DA0001", "审核员可见司机");

        var page = await service.GetDriversPageAsync(
            auditorId,
            new AdminDriverQueryRequest());
        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(driverId, page.Items[0].Id);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetDriversPageAsync(
                normalUserId,
                new AdminDriverQueryRequest()));
        Assert.AreEqual("无权查询后台司机列表。", exception.Message);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x =>
                x.ModuleCode == "DRIVER"
                && x.ActionCode == "ACCESS_DENIED"
                && x.ResourceType == "DRIVER"
                && x.ActorUserId == normalUserId);
        Assert.AreEqual(AuditActionResult.Failure, audit.ActionResult);
    }

    [TestMethod]
    public async Task GetDealsPage_ShouldReturnOrderFieldsWithFiltersAndSorting()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var lowDeal = await DealTestHelper.CreateActiveDealAsync(
            dbContext, amount: 800.00m, plateNumber: "沪A11111");
        var highDeal = await DealTestHelper.CreateActiveDealAsync(
            dbContext, amount: 1500.00m, plateNumber: "沪A12345");

        var page = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { PageSize = 20 });

        Assert.AreEqual(2, page.TotalCount);
        Assert.AreEqual(highDeal.DealId, page.Items[0].Id);

        var item = page.Items.Single(x => x.Id == highDeal.DealId);
        var deal = await dbContext.FreightDeals
            .AsNoTracking()
            .SingleAsync(x => x.Id == highDeal.DealId);
        Assert.AreEqual(deal.DealNo, item.DealNo);
        Assert.AreEqual(highDeal.FreightId, item.FreightId);
        Assert.IsFalse(string.IsNullOrWhiteSpace(item.FreightNo));
        Assert.AreEqual(deal.FreightTitleSnapshot, item.FreightTitleSnapshot);
        Assert.AreEqual("货主", item.PublisherNickname);
        Assert.AreEqual("报价司机", item.DriverName);
        Assert.AreEqual(highDeal.DriverId, item.DriverId);
        Assert.AreEqual("沪A12345", item.VehiclePlateNumberSnapshot);
        Assert.AreEqual(1500.00m, item.DealAmount);
        Assert.AreEqual("CNY", item.CurrencyCode);
        Assert.AreEqual(FreightDealStatus.Active, item.DealStatus);
        Assert.IsTrue(item.AcceptedAt > DateTime.MinValue);

        // 关键字匹配成交编号与车牌号。
        var byDealNo = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { Keyword = deal.DealNo });
        Assert.AreEqual(1, byDealNo.TotalCount);
        Assert.AreEqual(highDeal.DealId, byDealNo.Items[0].Id);

        var byPlate = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { Keyword = "沪A12345" });
        Assert.AreEqual(1, byPlate.TotalCount);
        Assert.AreEqual(highDeal.DealId, byPlate.Items[0].Id);

        // 成交状态筛选。
        var active = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { DealStatus = FreightDealStatus.Active });
        Assert.AreEqual(2, active.TotalCount);

        var cancelled = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { DealStatus = FreightDealStatus.Cancelled });
        Assert.AreEqual(0, cancelled.TotalCount);

        // 金额排序。
        var asc = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest
            {
                SortBy = "dealAmount",
                SortOrder = "asc"
            });
        Assert.AreEqual(lowDeal.DealId, asc.Items[0].Id);

        var desc = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest
            {
                SortBy = "dealAmount",
                SortOrder = "desc"
            });
        Assert.AreEqual(highDeal.DealId, desc.Items[0].Id);

        // 分页。
        var paged = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { PageNumber = 2, PageSize = 1 });
        Assert.AreEqual(2, paged.TotalCount);
        Assert.AreEqual(1, paged.Items.Count);
        Assert.AreEqual(lowDeal.DealId, paged.Items[0].Id);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetDealsPageAsync(
                adminId,
                new AdminDealQueryRequest { DealStatus = (FreightDealStatus)99 }));

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.GetDealsPageAsync(
                adminId,
                new AdminDealQueryRequest { SortBy = "dealRemark" }));
    }

    [TestMethod]
    public async Task GetDealsPage_ShouldReturnCloseRequestFieldsForPendingDeal()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var pendingDeal = await DealTestHelper.CreateActiveDealAsync(
            dbContext, plateNumber: "沪A30001");
        var activeDeal = await DealTestHelper.CreateActiveDealAsync(
            dbContext, plateNumber: "沪A30002");
        await DealTestHelper.EnableDealCloseManualAuditAsync(dbContext);

        var dealService = DealTestHelper.CreateDealService(dbContext);
        await dealService.RequestCloseAsync(
            pendingDeal.DriverUserId,
            pendingDeal.DealId,
            new RequestDealCloseRequest { Reason = "车辆故障" });

        var page = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest
            {
                DealStatus = FreightDealStatus.CancellationPending
            });

        Assert.AreEqual(1, page.TotalCount);
        var item = page.Items[0];
        Assert.AreEqual(pendingDeal.DealId, item.Id);
        Assert.AreEqual(pendingDeal.DriverUserId, item.CloseRequestedByUserId);
        Assert.AreEqual("司机", item.CloseRequestedByNickname);
        Assert.IsNotNull(item.CloseRequestedAt);
        Assert.AreEqual("车辆故障", item.CloseRequestReason);

        var activePage = await service.GetDealsPageAsync(
            adminId,
            new AdminDealQueryRequest { DealStatus = FreightDealStatus.Active });
        var activeItem = activePage.Items.Single(x => x.Id == activeDeal.DealId);
        Assert.IsNull(activeItem.CloseRequestedByUserId);
        Assert.IsNull(activeItem.CloseRequestedByNickname);
        Assert.IsNull(activeItem.CloseRequestedAt);
        Assert.IsNull(activeItem.CloseRequestReason);
    }

    [TestMethod]
    public async Task GetDealsPage_ShouldAllowAuditorAndDenyNormalUser()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var scenario = await DealTestHelper.CreateActiveDealAsync(dbContext);

        var page = await service.GetDealsPageAsync(
            auditorId,
            new AdminDealQueryRequest());
        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(scenario.DealId, page.Items[0].Id);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetDealsPageAsync(
                normalUserId,
                new AdminDealQueryRequest()));
        Assert.AreEqual("无权查询后台订单列表。", exception.Message);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x =>
                x.ModuleCode == "DEAL"
                && x.ActionCode == "ACCESS_DENIED"
                && x.ResourceType == "FREIGHT_DEAL"
                && x.ActorUserId == normalUserId);
        Assert.AreEqual(AuditActionResult.Failure, audit.ActionResult);
    }

    private static async Task<long> CreateCertificateAsync(
        CityRelayDbContext dbContext,
        long driverId,
        DriverCertificateType certificateType,
        bool isCurrent,
        DriverCertificateStatus status,
        DateOnly? issueDate = null,
        DateOnly? expiryDate = null,
        bool withNumber = true,
        string? auditRemark = null,
        DateTime? createdAt = null)
    {
        var now = createdAt ?? DateTime.UtcNow;

        var certificate = new DriverCertificate
        {
            CertificateNo = "CERT" + Guid.NewGuid().ToString("N")[..12],
            DriverId = driverId,
            CertificateType = certificateType,
            CertificateNumberCiphertext = withNumber ? [1, 2, 3, 4] : null,
            CertificateNumberHash = withNumber ? new byte[32] : null,
            IssueDate = issueDate,
            ExpiryDate = expiryDate,
            IsCurrent = isCurrent,
            CertificateStatus = status,
            AuditRemark = auditRemark,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.DriverCertificates.Add(certificate);
        await dbContext.SaveChangesAsync();

        return certificate.Id;
    }

    [TestMethod]
    public async Task GetDriverDetail_ShouldReturnDriverAndOnlyOwnCertificates()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var driverUserId = await CreateUserWithIdentityAsync(
            dbContext, "司机王五", "PHONE", "13944445555");
        var otherDriverUserId = await RbacTestHelper.CreateUserAsync(dbContext, "其他司机用户");

        var driverId = await CreateDriverAsync(
            dbContext, driverUserId, "DE0001", "王五",
            driverStatus: DriverStatus.Disabled,
            auditStatus: DriverAuditStatus.Approved);
        var otherDriverId = await CreateDriverAsync(
            dbContext, otherDriverUserId, "DE0002", "其他司机",
            auditStatus: DriverAuditStatus.Approved);

        var auditTime = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
        var driverEntity = await dbContext.Drivers.SingleAsync(x => x.Id == driverId);
        driverEntity.LastAuditRemark = "资料齐全，审核通过";
        driverEntity.LastAuditedAt = auditTime;
        driverEntity.LastAuditedByUserId = adminId;
        await dbContext.SaveChangesAsync();

        // 当前版本在前、历史版本在后；其他司机名下的证件不得混入。
        var currentId = await CreateCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.DrivingLicense,
            isCurrent: true,
            DriverCertificateStatus.Approved,
            issueDate: new DateOnly(2024, 3, 1),
            expiryDate: new DateOnly(2030, 3, 1),
            auditRemark: "驾驶证清晰有效",
            createdAt: new DateTime(2026, 5, 20, 0, 0, 0, DateTimeKind.Utc));
        var historyId = await CreateCertificateAsync(
            dbContext,
            driverId,
            DriverCertificateType.IdentityCard,
            isCurrent: false,
            DriverCertificateStatus.Rejected,
            withNumber: false,
            auditRemark: "证件照片模糊",
            createdAt: new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Utc));
        await CreateCertificateAsync(
            dbContext,
            otherDriverId,
            DriverCertificateType.QualificationCertificate,
            isCurrent: true,
            DriverCertificateStatus.Approved,
            createdAt: new DateTime(2026, 5, 25, 0, 0, 0, DateTimeKind.Utc));

        var detail = await service.GetDriverDetailAsync(adminId, driverId);

        Assert.AreEqual(driverId, detail.Id);
        Assert.AreEqual("DE0001", detail.DriverNo);
        Assert.AreEqual("王五", detail.DriverName);
        Assert.AreEqual(DriverStatus.Disabled, detail.DriverStatus);
        Assert.AreEqual(DriverAuditStatus.Approved, detail.AuditStatus);
        Assert.AreEqual("资料齐全，审核通过", detail.LastAuditRemark);
        Assert.AreEqual(auditTime, detail.LastAuditedAt);
        Assert.AreEqual(adminId, detail.LastAuditedByUserId);
        Assert.AreEqual(driverUserId, detail.UserId);
        Assert.AreEqual("司机王五", detail.UserNickname);
        Assert.AreEqual(UserStatus.Normal, detail.UserStatus);
        Assert.AreEqual(1, detail.UserIdentities.Count);
        Assert.AreEqual("139****5555", detail.UserIdentities[0].MaskedValue);
        Assert.IsTrue(detail.RowVersion.Length > 0);

        Assert.AreEqual(2, detail.Certificates.Count);
        Assert.AreEqual(currentId, detail.Certificates[0].Id);
        Assert.AreEqual(historyId, detail.Certificates[1].Id);
        Assert.IsTrue(detail.Certificates.All(x => x.DriverId == driverId));

        var current = detail.Certificates[0];
        Assert.AreEqual(DriverCertificateType.DrivingLicense, current.CertificateType);
        Assert.AreEqual(DriverCertificateStatus.Approved, current.CertificateStatus);
        Assert.IsTrue(current.IsCurrent);
        Assert.IsTrue(current.HasCertificateNumber);
        Assert.AreEqual(new DateOnly(2024, 3, 1), current.IssueDate);
        Assert.AreEqual(new DateOnly(2030, 3, 1), current.ExpiryDate);
        Assert.AreEqual("驾驶证清晰有效", current.AuditRemark);
        StringAssert.StartsWith(current.CertificateNo, "CERT");

        var history = detail.Certificates[1];
        Assert.AreEqual(DriverCertificateType.IdentityCard, history.CertificateType);
        Assert.AreEqual(DriverCertificateStatus.Rejected, history.CertificateStatus);
        Assert.IsFalse(history.IsCurrent);
        Assert.IsFalse(history.HasCertificateNumber);
        Assert.IsNull(history.IssueDate);
        Assert.IsNull(history.ExpiryDate);
        Assert.AreEqual("证件照片模糊", history.AuditRemark);
    }

    [TestMethod]
    public async Task GetDriverDetail_WhenDriverHasNoCertificates_ShouldReturnEmptyList()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var driverUserId = await RbacTestHelper.CreateUserAsync(dbContext, "无证件司机用户");
        var otherUserId = await RbacTestHelper.CreateUserAsync(dbContext, "有证件司机用户");

        var driverId = await CreateDriverAsync(
            dbContext, driverUserId, "DE0101", "无证件司机");
        var otherDriverId = await CreateDriverAsync(
            dbContext, otherUserId, "DE0102", "有证件司机");

        await CreateCertificateAsync(
            dbContext,
            otherDriverId,
            DriverCertificateType.IdentityCard,
            isCurrent: true,
            DriverCertificateStatus.Pending);

        var detail = await service.GetDriverDetailAsync(adminId, driverId);

        Assert.AreEqual(driverId, detail.Id);
        Assert.AreEqual("无证件司机", detail.DriverName);
        Assert.IsNotNull(detail.Certificates);
        Assert.AreEqual(0, detail.Certificates.Count);
    }

    [TestMethod]
    public async Task GetDriverDetail_ShouldEnforcePermissionNotFoundAndInvalidId()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var driverUserId = await RbacTestHelper.CreateUserAsync(dbContext, "司机用户");
        var driverId = await CreateDriverAsync(
            dbContext, driverUserId, "DE0201", "权限测试司机");

        // 审核员具备 DRIVER_AUDIT，可查看详情。
        var allowed = await service.GetDriverDetailAsync(auditorId, driverId);
        Assert.AreEqual(driverId, allowed.Id);

        // 普通用户无权限：拒绝并写入失败审计。
        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetDriverDetailAsync(normalUserId, driverId));
        Assert.AreEqual("无权查看后台司机详情。", exception.Message);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x =>
                x.ModuleCode == "DRIVER"
                && x.ActionCode == "ACCESS_DENIED"
                && x.ResourceType == "DRIVER"
                && x.ActorUserId == normalUserId);
        Assert.AreEqual(AuditActionResult.Failure, audit.ActionResult);

        // 司机不存在：KeyNotFoundException（控制器映射为 404）。
        var missing = await Assert.ThrowsExceptionAsync<KeyNotFoundException>(() =>
            service.GetDriverDetailAsync(auditorId, 999999));
        Assert.AreEqual("司机档案不存在。", missing.Message);

        // 非法司机 ID：参数错误。
        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetDriverDetailAsync(auditorId, 0));
    }

    private static async Task<long> CreateFreightForAdminQueryAsync(
        CityRelayDbContext dbContext,
        long publisherUserId,
        string freightNo,
        string freightTitle,
        string cargoName,
        string? cargoType,
        FreightStatus freightStatus,
        FreightAuditStatus auditStatus,
        int freightVersion,
        DateTime? publishedAt = null,
        DateTime? expiresAt = null,
        DateTime? createdAt = null,
        decimal? expectedPrice = null,
        FreightPricingType pricingType = FreightPricingType.DriverQuotation,
        FreightLoadingTimeType loadingTimeType = FreightLoadingTimeType.Negotiable,
        decimal? weight = null,
        byte? weightUnit = null)
    {
        var now = createdAt ?? DateTime.UtcNow;

        var freight = new Freight
        {
            FreightNo = freightNo,
            PublisherUserId = publisherUserId,
            FreightTitle = freightTitle,
            CargoName = cargoName,
            CargoType = cargoType,
            Weight = weight,
            WeightUnit = weightUnit,
            OriginProvinceCode = "310000",
            OriginCityCode = "310100",
            // 敏感字段写入测试值，验证后台列表不返回地址与联系人信息。
            OriginAddressCiphertext = [9, 9, 9],
            DestinationProvinceCode = "110000",
            DestinationCityCode = "110100",
            DestinationAddressCiphertext = [8, 8, 8],
            LoadingContactName = "装货联系人",
            LoadingContactPhoneCiphertext = [7, 7, 7],
            UnloadingContactName = "卸货联系人",
            UnloadingContactPhoneCiphertext = [6, 6, 6],
            LoadingTimeType = loadingTimeType,
            PricingType = pricingType,
            ExpectedPrice = expectedPrice,
            CurrencyCode = "CNY",
            VisibilityType = FreightVisibilityType.Public,
            FreightStatus = freightStatus,
            AuditStatus = auditStatus,
            FreightVersion = freightVersion,
            PublishedAt = publishedAt,
            ExpiresAt = expiresAt,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Freights.Add(freight);
        await dbContext.SaveChangesAsync();

        return freight.Id;
    }

    [TestMethod]
    public async Task GetFreightsPage_ShouldReturnFreightFieldsWithFiltersSortingAndPaging()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);
        var publisherA = await FreightTestHelper.CreateUserAsync(dbContext, "货主甲");
        var publisherB = await FreightTestHelper.CreateUserAsync(dbContext, "货主乙");

        var baseTime = new DateTime(2027, 1, 1, 8, 0, 0, DateTimeKind.Utc);
        var freight1Id = await CreateFreightForAdminQueryAsync(
            dbContext,
            publisherA,
            "FTEST-A-0001",
            "上海到北京钢材运输",
            "钢材",
            "建材",
            FreightStatus.Recruiting,
            FreightAuditStatus.Approved,
            freightVersion: 2,
            publishedAt: baseTime.AddHours(6),
            expiresAt: baseTime.AddDays(5),
            createdAt: baseTime.AddHours(1),
            expectedPrice: 1500.00m,
            pricingType: FreightPricingType.Fixed,
            loadingTimeType: FreightLoadingTimeType.Negotiable,
            weight: 10.5m,
            weightUnit: 1);
        var freight2Id = await CreateFreightForAdminQueryAsync(
            dbContext,
            publisherB,
            "FTEST-B-0002",
            "广州到深圳服装运输",
            "服装",
            null,
            FreightStatus.Draft,
            FreightAuditStatus.NotSubmitted,
            freightVersion: 1,
            createdAt: baseTime.AddHours(2));
        var freight3Id = await CreateFreightForAdminQueryAsync(
            dbContext,
            publisherA,
            "FTEST-C-0003",
            "杭州到南京设备运输",
            "设备",
            null,
            FreightStatus.Expired,
            FreightAuditStatus.Rejected,
            freightVersion: 3,
            publishedAt: baseTime.AddHours(3),
            expiresAt: baseTime.AddDays(-1),
            createdAt: baseTime.AddHours(3),
            expectedPrice: 2200.00m,
            pricingType: FreightPricingType.FixedNegotiable,
            loadingTimeType: FreightLoadingTimeType.AsSoonAsPossible);

        var storedFreight1 = await dbContext.Freights
            .AsNoTracking()
            .SingleAsync(x => x.Id == freight1Id);

        // 默认按 Id 倒序返回全部货源。
        var page = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { PageSize = 20 });
        Assert.AreEqual(3, page.TotalCount);
        CollectionAssert.AreEqual(
            new[] { freight3Id, freight2Id, freight1Id },
            page.Items.Select(x => x.Id).ToArray());

        var item = page.Items.Single(x => x.Id == freight1Id);
        Assert.AreEqual("FTEST-A-0001", item.FreightNo);
        Assert.AreEqual(publisherA, item.PublisherUserId);
        Assert.AreEqual("货主甲", item.PublisherNickname);
        Assert.AreEqual("上海到北京钢材运输", item.FreightTitle);
        Assert.AreEqual("钢材", item.CargoName);
        Assert.AreEqual("建材", item.CargoType);
        Assert.AreEqual(10.5m, item.Weight);
        Assert.AreEqual((byte)1, item.WeightUnit);
        Assert.IsNull(item.Volume);
        Assert.IsNull(item.Quantity);
        Assert.AreEqual(storedFreight1.OriginProvinceCode, item.OriginProvinceCode);
        Assert.AreEqual(storedFreight1.OriginCityCode, item.OriginCityCode);
        Assert.AreEqual(storedFreight1.DestinationProvinceCode, item.DestinationProvinceCode);
        Assert.AreEqual(storedFreight1.DestinationCityCode, item.DestinationCityCode);
        Assert.AreEqual(FreightLoadingTimeType.Negotiable, item.LoadingTimeType);
        Assert.AreEqual(FreightPricingType.Fixed, item.PricingType);
        Assert.AreEqual(1500.00m, item.ExpectedPrice);
        Assert.AreEqual("CNY", item.CurrencyCode);
        Assert.AreEqual(FreightVisibilityType.Public, item.VisibilityType);
        Assert.AreEqual(FreightStatus.Recruiting, item.FreightStatus);
        Assert.AreEqual(FreightAuditStatus.Approved, item.AuditStatus);
        Assert.AreEqual(2, item.FreightVersion);
        Assert.AreEqual(baseTime.AddHours(6), item.PublishedAt);
        Assert.AreEqual(baseTime.AddHours(1), item.CreatedAt);
        Assert.AreEqual(baseTime.AddHours(1), item.UpdatedAt);
        Assert.IsTrue(item.RowVersion.Length > 0);
        CollectionAssert.AreEqual(storedFreight1.RowVersion, item.RowVersion);

        // 列表项类型不暴露地址、联系人、联系电话等敏感字段。
        var propertyNames = typeof(AdminFreightListItemDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(x => x.Name)
            .ToList();
        Assert.IsFalse(propertyNames.Any(x => x.Contains("Address", StringComparison.Ordinal)));
        Assert.IsFalse(propertyNames.Any(x => x.Contains("Contact", StringComparison.Ordinal)));
        Assert.IsFalse(propertyNames.Any(x => x.Contains("Phone", StringComparison.Ordinal)));
        Assert.IsFalse(propertyNames.Any(x => x.Contains("Ciphertext", StringComparison.Ordinal)));

        // 关键字：货源编号、标题、货物名称、货主昵称。
        var byFreightNo = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { Keyword = "FTEST-B-0002" });
        Assert.AreEqual(1, byFreightNo.TotalCount);
        Assert.AreEqual(freight2Id, byFreightNo.Items[0].Id);

        var byTitle = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { Keyword = "钢材运输" });
        Assert.AreEqual(1, byTitle.TotalCount);
        Assert.AreEqual(freight1Id, byTitle.Items[0].Id);

        var byCargoName = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { Keyword = "设备" });
        Assert.AreEqual(1, byCargoName.TotalCount);
        Assert.AreEqual(freight3Id, byCargoName.Items[0].Id);

        var byPublisher = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { Keyword = "货主甲" });
        Assert.AreEqual(2, byPublisher.TotalCount);
        CollectionAssert.AreEquivalent(
            new[] { freight1Id, freight3Id },
            byPublisher.Items.Select(x => x.Id).ToArray());

        // 货源状态与审核状态筛选（含组合）。
        var recruiting = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { FreightStatus = FreightStatus.Recruiting });
        Assert.AreEqual(1, recruiting.TotalCount);
        Assert.AreEqual(freight1Id, recruiting.Items[0].Id);

        var rejected = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { AuditStatus = FreightAuditStatus.Rejected });
        Assert.AreEqual(1, rejected.TotalCount);
        Assert.AreEqual(freight3Id, rejected.Items[0].Id);

        var draftNotSubmitted = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                FreightStatus = FreightStatus.Draft,
                AuditStatus = FreightAuditStatus.NotSubmitted
            });
        Assert.AreEqual(1, draftNotSubmitted.TotalCount);
        Assert.AreEqual(freight2Id, draftNotSubmitted.Items[0].Id);

        var noMatch = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                FreightStatus = FreightStatus.Recruiting,
                AuditStatus = FreightAuditStatus.Rejected
            });
        Assert.AreEqual(0, noMatch.TotalCount);

        // 版本排序（升/降）。
        var versionAsc = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                SortBy = "freightVersion",
                SortOrder = "asc"
            });
        CollectionAssert.AreEqual(
            new[] { freight2Id, freight1Id, freight3Id },
            versionAsc.Items.Select(x => x.Id).ToArray());

        var versionDesc = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                SortBy = "freightVersion",
                SortOrder = "desc"
            });
        CollectionAssert.AreEqual(
            new[] { freight3Id, freight1Id, freight2Id },
            versionDesc.Items.Select(x => x.Id).ToArray());

        // 货源编号排序。
        var noDesc = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                SortBy = "freightNo",
                SortOrder = "desc"
            });
        CollectionAssert.AreEqual(
            new[] { freight3Id, freight2Id, freight1Id },
            noDesc.Items.Select(x => x.Id).ToArray());

        // 创建时间升序。
        var createdAsc = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                SortBy = "createdAt",
                SortOrder = "asc"
            });
        CollectionAssert.AreEqual(
            new[] { freight1Id, freight2Id, freight3Id },
            createdAsc.Items.Select(x => x.Id).ToArray());

        // 发布时间倒序：未发布（null）排在最后。
        var publishedDesc = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest
            {
                SortBy = "publishedAt",
                SortOrder = "desc"
            });
        Assert.AreEqual(freight1Id, publishedDesc.Items[0].Id);
        Assert.AreEqual(freight2Id, publishedDesc.Items[^1].Id);

        // 分页（默认 Id 倒序，第 2 页每页 1 条为中间项）。
        var paged = await service.GetFreightsPageAsync(
            adminId,
            new AdminFreightQueryRequest { PageNumber = 2, PageSize = 1 });
        Assert.AreEqual(3, paged.TotalCount);
        Assert.AreEqual(1, paged.Items.Count);
        Assert.AreEqual(freight2Id, paged.Items[0].Id);
    }

    [TestMethod]
    public async Task GetFreightsPage_ShouldAllowAuditorAndDenyNormalUser()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var auditorId = await RbacTestHelper.CreateAuditorAsync(dbContext);
        var normalUserId = await RbacTestHelper.CreateUserAsync(dbContext, "普通用户");
        var publisherId = await FreightTestHelper.CreateUserAsync(dbContext, "货源货主");
        var freightId = await CreateFreightForAdminQueryAsync(
            dbContext,
            publisherId,
            "FTEST-PERM-01",
            "权限测试货源",
            "钢材",
            null,
            FreightStatus.Recruiting,
            FreightAuditStatus.Approved,
            freightVersion: 1);

        // 审核员默认持有 FREIGHT_AUDIT，可查询货源列表。
        var page = await service.GetFreightsPageAsync(
            auditorId,
            new AdminFreightQueryRequest());
        Assert.AreEqual(1, page.TotalCount);
        Assert.AreEqual(freightId, page.Items[0].Id);

        var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(() =>
            service.GetFreightsPageAsync(
                normalUserId,
                new AdminFreightQueryRequest()));
        Assert.AreEqual("无权查询后台货源列表。", exception.Message);

        var audit = await dbContext.AuditLogs
            .AsNoTracking()
            .SingleAsync(x =>
                x.ModuleCode == "FREIGHT"
                && x.ActionCode == "ACCESS_DENIED"
                && x.ResourceType == "FREIGHT"
                && x.ActorUserId == normalUserId);
        Assert.AreEqual(AuditActionResult.Failure, audit.ActionResult);
        StringAssert.Contains(audit.ActionSummary ?? string.Empty, "无权查询后台货源列表");
    }

    [TestMethod]
    public async Task GetFreightsPage_ShouldRejectInvalidParameters()
    {
        EnsureConfigured();

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var adminId = await RbacTestHelper.CreateAdminAsync(dbContext);

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetFreightsPageAsync(
                adminId,
                new AdminFreightQueryRequest { PageNumber = 0 }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetFreightsPageAsync(
                adminId,
                new AdminFreightQueryRequest { PageSize = 101 }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetFreightsPageAsync(
                adminId,
                new AdminFreightQueryRequest { FreightStatus = (FreightStatus)99 }));

        await Assert.ThrowsExceptionAsync<ArgumentOutOfRangeException>(() =>
            service.GetFreightsPageAsync(
                adminId,
                new AdminFreightQueryRequest { AuditStatus = (FreightAuditStatus)99 }));

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.GetFreightsPageAsync(
                adminId,
                new AdminFreightQueryRequest { SortBy = "loadingContactPhone" }));

        await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
            service.GetFreightsPageAsync(
                adminId,
                new AdminFreightQueryRequest { SortOrder = "up" }));
    }

    private static void EnsureConfigured()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
        }
    }
}
