using CityRelay.Application.Users.Models;
using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Entities.Users;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using CityRelay.Infrastructure.Services.Users;
using CityRelay.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CityRelay.IntegrationTests.Users;

/// <summary>
/// 用户资料与登录身份管理服务集成测试（DB01）。
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class UserProfileServiceTests
{
    private static UserProfileService CreateService(
        CityRelayDbContext dbContext)
    {
        var options = Options.Create(new SecurityOptions());

        return new UserProfileService(
            dbContext,
            new SecurityCryptoService(options));
    }

    private static async Task<long> CreateUserAsync(
        CityRelayDbContext dbContext,
        string nickname = "资料测试用户")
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

    private static async Task<long> CreateIdentityAsync(
        CityRelayDbContext dbContext,
        long userId,
        string identityValue)
    {
        var now = DateTime.UtcNow;

        var identity = new UserIdentity
        {
            UserId = userId,
            ProviderCode = "PHONE",
            ProviderAppScope = "APP",
            IdentityValueHash = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(identityValue)),
            IsVerified = true,
            VerifiedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.UserIdentities.Add(identity);
        await dbContext.SaveChangesAsync();

        return identity.Id;
    }

    private static async Task<long> CreateAvatarFileAsync(
        CityRelayDbContext dbContext,
        long uploadedByUserId)
    {
        var now = DateTime.UtcNow;

        var file = new FileRecord
        {
            FileNo = Guid.NewGuid().ToString("N"),
            OriginalFileName = "avatar.jpg",
            StoredFileName = $"{Guid.NewGuid():N}.jpg",
            StorageProvider = FileStorageProvider.LocalFileSystem,
            StorageContainer = "avatars",
            StoragePath = $"avatars/{Guid.NewGuid():N}.jpg",
            FileExtension = ".jpg",
            ContentType = "image/jpeg",
            FileSize = 1024,
            FileCategory = FileCategory.UserAvatar,
            FileStatus = FileStatus.Active,
            UploadedByUserId = uploadedByUserId,
            UploadedAt = now,
            CreatedAt = now
        };

        dbContext.FileRecords.Add(file);
        await dbContext.SaveChangesAsync();

        return file.Id;
    }

    [TestMethod]
    public async Task BindIdentity_ShouldSucceedAndRejectDuplicate()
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

        var identity = await service.BindIdentityAsync(
            userId,
            new BindIdentityRequest
            {
                ProviderCode = "PHONE",
                ProviderAppScope = "APP",
                IdentityValue = "13800138000"
            });

        Assert.IsTrue(identity.Id > 0);
        Assert.AreEqual("PHONE", identity.ProviderCode);
        Assert.IsTrue(identity.IsVerified);

        // 同一身份不能重复绑定。
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.BindIdentityAsync(
                userId,
                new BindIdentityRequest
                {
                    ProviderCode = "PHONE",
                    ProviderAppScope = "APP",
                    IdentityValue = "13800138000"
                }));

        dbContext.ChangeTracker.Clear();

        var stored = await dbContext.UserIdentities
            .SingleAsync(x => x.Id == identity.Id);

        // 敏感值必须密文保存，且不得出现明文。
        Assert.IsNotNull(stored.IdentityValueCiphertext);
        Assert.AreEqual(32, stored.IdentityValueHash.Length);

        var identityValues = await dbContext.UserIdentities
            .Where(x => x.UserId == userId)
            .Select(x => x.IdentityValueCiphertext)
            .ToListAsync();

        foreach (var value in identityValues)
        {
            Assert.IsNotNull(value);

            Assert.IsFalse(
                System.Text.Encoding.UTF8.GetString(value)
                    .Contains("13800138000"));
        }
    }

    [TestMethod]
    public async Task BindIdentity_BoundToAnotherUser_ShouldBeRejected()
    {
        if (!SqlServerTestDatabase.IsConfigured)
        {
            Assert.Inconclusive("未配置 SQL Server 测试库连接。");
            return;
        }

        await using var testDb = await SqlServerTestDatabase.CreateAsync();
        var dbContext = testDb.DbContext;
        var service = CreateService(dbContext);

        var firstUserId = await CreateUserAsync(dbContext);
        var secondUserId = await CreateUserAsync(dbContext, "第二个用户");

        await service.BindIdentityAsync(
            firstUserId,
            new BindIdentityRequest
            {
                ProviderCode = "PHONE",
                ProviderAppScope = "APP",
                IdentityValue = "13900139000"
            });

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.BindIdentityAsync(
                secondUserId,
                new BindIdentityRequest
                {
                    ProviderCode = "PHONE",
                    ProviderAppScope = "APP",
                    IdentityValue = "13900139000"
                }));
    }

    [TestMethod]
    public async Task UnbindIdentity_LastIdentity_ShouldBeRejected()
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
        var identityId = await CreateIdentityAsync(
            dbContext,
            userId,
            "13700137000");

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.UnbindIdentityAsync(userId, identityId));
    }

    [TestMethod]
    public async Task UnbindIdentity_ShouldRemoveBinding()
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
        var firstIdentityId = await CreateIdentityAsync(
            dbContext,
            userId,
            "13700137000");

        await CreateIdentityAsync(dbContext, userId, "13700137001");

        await service.UnbindIdentityAsync(userId, firstIdentityId);

        dbContext.ChangeTracker.Clear();

        var remaining = await dbContext.UserIdentities
            .Where(x => x.UserId == userId)
            .ToListAsync();

        Assert.AreEqual(1, remaining.Count);
        Assert.AreNotEqual(firstIdentityId, remaining[0].Id);
    }

    [TestMethod]
    public async Task UpdateProfile_ShouldChangeNicknameAndAvatar()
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
        var avatarFileId = await CreateAvatarFileAsync(dbContext, userId);

        var profile = await service.UpdateProfileAsync(
            userId,
            new UpdateProfileRequest
            {
                Nickname = "新昵称",
                AvatarFileId = avatarFileId
            });

        Assert.AreEqual("新昵称", profile.Nickname);
        Assert.AreEqual(avatarFileId, profile.AvatarFileId);
    }

    [TestMethod]
    public async Task UpdateProfile_WithAvatarOfOtherUser_ShouldBeRejected()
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
        var otherUserId = await CreateUserAsync(dbContext, "他人");
        var otherAvatarFileId = await CreateAvatarFileAsync(
            dbContext,
            otherUserId);

        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.UpdateProfileAsync(
                userId,
                new UpdateProfileRequest
                {
                    AvatarFileId = otherAvatarFileId
                }));
    }

    [TestMethod]
    public async Task DeactivateAccount_ShouldCancelAccountRevokeSessionsAndKeepIdentities()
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
        var identityId = await CreateIdentityAsync(
            dbContext,
            userId,
            "13600136000");

        var now = DateTime.UtcNow;

        dbContext.UserSessions.Add(new UserSession
        {
            SessionNo = Guid.NewGuid().ToString("N"),
            UserId = userId,
            RefreshTokenHash = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes("token")),
            ExpiresAt = now.AddDays(7),
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync();

        await service.DeactivateAccountAsync(userId);

        dbContext.ChangeTracker.Clear();

        var user = await dbContext.Users.SingleAsync(x => x.Id == userId);
        Assert.AreEqual(UserStatus.Cancelled, user.UserStatus);

        var session = await dbContext.UserSessions
            .SingleAsync(x => x.UserId == userId);
        Assert.IsNotNull(session.RevokedAt);

        // 登录身份必须保留，避免同一身份被用于重复注册新账户。
        var identity = await dbContext.UserIdentities
            .SingleAsync(x => x.Id == identityId);
        Assert.AreEqual(userId, identity.UserId);

        // 重复注销被拒绝。
        await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
            service.DeactivateAccountAsync(userId));
    }
}
