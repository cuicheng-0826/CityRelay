using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Auth;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Auth;

/// <summary>
/// 存量账号初始密码种子（UserPasswordSeeder）集成测试。
/// </summary>
[TestClass]
public sealed class UserPasswordSeederTests
{
    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname,
        byte[]? passwordHash = null)
    {
        var now = DateTime.UtcNow;
        var user = new User
        {
            UserNo = Guid.NewGuid().ToString("N"),
            Nickname = nickname,
            UserStatus = UserStatus.Normal,
            PasswordHash = passwordHash,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();
        return user.Id;
    }

    [TestMethod]
    public async Task SeedAsync_ShouldSetDefaultPasswordOnlyForUsersWithoutPassword()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;

        var legacyUserId = await CreateUserAsync(dbContext, "无密码存量账号");
        var existingHash = PasswordHasher.Hash("Existing123");
        var existingUserId = await CreateUserAsync(dbContext, "已有密码账号", existingHash);

        dbContext.ChangeTracker.Clear();

        var firstRun = await UserPasswordSeeder.SeedAsync(dbContext, "123456");

        Assert.AreEqual(1, firstRun);

        dbContext.ChangeTracker.Clear();

        var legacyUser = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == legacyUserId);
        var existingUser = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == existingUserId);

        Assert.IsNotNull(legacyUser.PasswordHash);
        Assert.IsTrue(PasswordHasher.Verify("123456", legacyUser.PasswordHash));
        Assert.IsFalse(PasswordHasher.Verify("Existing123", legacyUser.PasswordHash));

        // 已有密码的账号不被覆盖。
        Assert.IsNotNull(existingUser.PasswordHash);
        Assert.IsTrue(PasswordHasher.Verify("Existing123", existingUser.PasswordHash));
        Assert.IsFalse(PasswordHasher.Verify("123456", existingUser.PasswordHash));

        // 幂等：再次执行不再修改任何账号。
        var secondRun = await UserPasswordSeeder.SeedAsync(dbContext, "123456");
        Assert.AreEqual(0, secondRun);
    }

    [TestMethod]
    public async Task SeedAsync_WhenConfiguredPasswordBlank_ShouldFallbackToDefault()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var userId = await CreateUserAsync(dbContext, "默认密码账号");

        dbContext.ChangeTracker.Clear();

        Assert.AreEqual(
            "123456",
            UserPasswordSeeder.ResolveDefaultPassword(null));
        Assert.AreEqual(
            "123456",
            UserPasswordSeeder.ResolveDefaultPassword("   "));
        Assert.AreEqual(
            "CustomPass1",
            UserPasswordSeeder.ResolveDefaultPassword("CustomPass1"));

        var seeded = await UserPasswordSeeder.SeedAsync(dbContext, null);
        Assert.AreEqual(1, seeded);

        dbContext.ChangeTracker.Clear();

        var user = await dbContext.Users
            .AsNoTracking()
            .SingleAsync(x => x.Id == userId);
        Assert.IsTrue(PasswordHasher.Verify("123456", user.PasswordHash));
    }
}
