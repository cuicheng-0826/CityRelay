using CityRelay.Infrastructure.Persistence;
using CityRelay.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Auth;

/// <summary>
/// 存量账号初始密码种子。
/// 为尚未设置密码（PasswordHash 为空）的账号设置统一初始密码；
/// 幂等：已有密码的账号不会被覆盖。
/// </summary>
public static class UserPasswordSeeder
{
    /// <summary>
    /// 初始密码配置键（环境变量 <c>Security__DefaultUserPassword</c>）。
    /// </summary>
    public const string DefaultPasswordConfigKey = "Security:DefaultUserPassword";

    /// <summary>
    /// 未配置时使用的初始密码。
    /// </summary>
    public const string FallbackDefaultPassword = "123456";

    /// <summary>
    /// 解析实际生效的初始密码：配置为空时使用 <see cref="FallbackDefaultPassword"/>。
    /// </summary>
    public static string ResolveDefaultPassword(string? configuredPassword)
    {
        return string.IsNullOrWhiteSpace(configuredPassword)
            ? FallbackDefaultPassword
            : configuredPassword;
    }

    /// <summary>
    /// 为所有未设置密码的存量账号写入初始密码摘要，返回本次处理的账号数。
    /// </summary>
    public static async Task<int> SeedAsync(
        CityRelayDbContext dbContext,
        string? configuredPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);

        var defaultPassword = ResolveDefaultPassword(configuredPassword);

        var usersWithoutPassword = await dbContext.Users
            .Where(x => x.PasswordHash == null)
            .ToListAsync(cancellationToken);

        if (usersWithoutPassword.Count == 0)
        {
            return 0;
        }

        var now = DateTime.UtcNow;

        foreach (var user in usersWithoutPassword)
        {
            user.PasswordHash = PasswordHasher.Hash(defaultPassword);
            user.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return usersWithoutPassword.Count;
    }
}
