using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CityRelay.Infrastructure.Security;

/// <summary>
/// 用户登录密码的单向摘要工具（PBKDF2-HMAC-SHA256）。
/// 存储格式（定长 53 字节）：
/// [1 字节版本号=1][4 字节迭代次数（大端）][16 字节随机盐][32 字节派生密钥]。
/// 摘要不可逆，不保存明文；校验使用固定时间比较。
/// </summary>
public static class PasswordHasher
{
    /// <summary>
    /// 当前摘要格式版本。
    /// </summary>
    public const byte CurrentVersion = 1;

    /// <summary>
    /// 默认迭代次数。
    /// </summary>
    public const int DefaultIterations = 100_000;

    /// <summary>
    /// 摘要字节长度（1 + 4 + 16 + 32）。
    /// </summary>
    public const int HashLength = 53;

    private const int IterationsOffset = 1;
    private const int SaltOffset = 5;
    private const int SaltSize = 16;
    private const int KeyOffset = 21;
    private const int KeySize = 32;

    /// <summary>
    /// 为密码生成带随机盐的摘要。
    /// </summary>
    public static byte[] Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            DefaultIterations,
            HashAlgorithmName.SHA256,
            KeySize);

        var result = new byte[HashLength];
        result[0] = CurrentVersion;
        BinaryPrimitives.WriteInt32BigEndian(
            result.AsSpan(IterationsOffset, 4),
            DefaultIterations);
        salt.CopyTo(result.AsSpan(SaltOffset, SaltSize));
        key.CopyTo(result.AsSpan(KeyOffset, KeySize));

        return result;
    }

    /// <summary>
    /// 校验密码是否与摘要匹配。摘要为空、格式不符或密码不匹配时返回 false。
    /// </summary>
    public static bool Verify(string? password, byte[]? passwordHash)
    {
        if (string.IsNullOrEmpty(password) ||
            passwordHash is null ||
            passwordHash.Length != HashLength ||
            passwordHash[0] != CurrentVersion)
        {
            return false;
        }

        var iterations = BinaryPrimitives.ReadInt32BigEndian(
            passwordHash.AsSpan(IterationsOffset, 4));

        if (iterations <= 0)
        {
            return false;
        }

        var salt = passwordHash.AsSpan(SaltOffset, SaltSize);
        var expected = passwordHash.AsSpan(KeyOffset, KeySize);

        var actual = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            KeySize);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
