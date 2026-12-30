using CityRelay.Infrastructure.Security;

namespace CityRelay.WebApi.Infrastructure;

/// <summary>
/// 安全配置启动校验。
/// </summary>
/// <remarks>
/// 签名密钥、HMC 密钥与加密密钥必须由环境变量或安全配置提供，
/// 例如 Security__JwtSigningKey。生产环境禁止使用代码内置的开发默认值。
/// </remarks>
public static class SecurityOptionsValidator
{
    private const int MinimumKeyLength = 32;

    /// <summary>
    /// 校验安全配置；不满足要求时抛出异常阻止启动。
    /// </summary>
    public static void Validate(
        SecurityOptions options,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.JwtSigningKey) ||
            options.JwtSigningKey.Length < MinimumKeyLength)
        {
            throw new InvalidOperationException(
                $"Security:JwtSigningKey 未配置或长度不足 {MinimumKeyLength} 个字符。");
        }

        if (string.IsNullOrWhiteSpace(options.HmacKey) ||
            options.HmacKey.Length < MinimumKeyLength)
        {
            throw new InvalidOperationException(
                $"Security:HmacKey 未配置或长度不足 {MinimumKeyLength} 个字符。");
        }

        if (string.IsNullOrWhiteSpace(options.EncryptionKey) ||
            options.EncryptionKey.Length < MinimumKeyLength)
        {
            throw new InvalidOperationException(
                $"Security:EncryptionKey 未配置或长度不足 {MinimumKeyLength} 个字符。");
        }

        if (string.IsNullOrWhiteSpace(options.JwtIssuer))
        {
            throw new InvalidOperationException("Security:JwtIssuer 未配置。");
        }

        if (string.IsNullOrWhiteSpace(options.JwtAudience))
        {
            throw new InvalidOperationException("Security:JwtAudience 未配置。");
        }

        if (options.AccessTokenMinutes <= 0)
        {
            throw new InvalidOperationException(
                "Security:AccessTokenMinutes 必须大于 0。");
        }

        if (options.RefreshTokenDays <= 0)
        {
            throw new InvalidOperationException(
                "Security:RefreshTokenDays 必须大于 0。");
        }

        if (!environment.IsDevelopment() &&
            IsBuiltInDevelopmentKey(options))
        {
            throw new InvalidOperationException(
                "非开发环境禁止使用内置默认安全密钥，请通过环境变量或安全配置提供。");
        }
    }

    /// <summary>
    /// 判断是否仍在使用代码内置的开发默认密钥。
    /// </summary>
    public static bool IsBuiltInDevelopmentKey(SecurityOptions options)
    {
        return string.Equals(
                options.JwtSigningKey,
                new SecurityOptions().JwtSigningKey,
                StringComparison.Ordinal)
            || string.Equals(
                options.HmacKey,
                new SecurityOptions().HmacKey,
                StringComparison.Ordinal)
            || string.Equals(
                options.EncryptionKey,
                new SecurityOptions().EncryptionKey,
                StringComparison.Ordinal);
    }
}
