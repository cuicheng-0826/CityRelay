using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace CityRelay.Infrastructure.Security;

/// <summary>
/// 提供带密钥 HMAC-SHA256 摘要、AES-GCM 加密、Refresh Token 哈希与 JWT 签发。
/// </summary>
public sealed class SecurityCryptoService
{
    private readonly SecurityOptions _options;
    private readonly byte[] _hmacKeyBytes;
    private readonly byte[] _aesKeyBytes;

    public SecurityCryptoService(IOptions<SecurityOptions> options)
    {
        _options = options.Value;
        _hmacKeyBytes = SHA256.HashData(Encoding.UTF8.GetBytes(_options.HmacKey));
        _aesKeyBytes = SHA256.HashData(Encoding.UTF8.GetBytes(_options.EncryptionKey));
    }

    /// <summary>
    /// 计算带密钥的 HMAC-SHA256 摘要（32 字节），用于敏感字段查重。
    /// </summary>
    public byte[] ComputeIdentityHmac(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        using var hmac = new HMACSHA256(_hmacKeyBytes);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(value.Trim()));
    }

    /// <summary>
    /// 使用 AES-256-GCM 加密敏感明文。
    /// </summary>
    public byte[] EncryptSensitive(string plaintext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];

        using var aes = new AesGcm(_aesKeyBytes, AesGcm.TagByteSizes.MaxSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var result = new byte[nonce.Length + tag.Length + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, result, nonce.Length, tag.Length);
        Buffer.BlockCopy(cipherBytes, 0, result, nonce.Length + tag.Length, cipherBytes.Length);
        return result;
    }

    /// <summary>
    /// 解密由 <see cref="EncryptSensitive"/> 生成的密文。
    /// 密文布局：nonce（12 字节）+ tag（16 字节）+ 正文。
    /// </summary>
    public string DecryptSensitive(byte[] ciphertext)
    {
        ArgumentNullException.ThrowIfNull(ciphertext);

        const int nonceSize = 12;
        const int tagSize = 16;

        if (ciphertext.Length < nonceSize + tagSize)
        {
            throw new CryptographicException("密文长度不足，无法解密。");
        }

        var nonce = ciphertext.AsSpan(0, nonceSize);
        var tag = ciphertext.AsSpan(nonceSize, tagSize);
        var cipherBytes = ciphertext.AsSpan(nonceSize + tagSize);
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(_aesKeyBytes, AesGcm.TagByteSizes.MaxSize);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }

    /// <summary>
    /// 生成高熵 Refresh Token 明文（仅返回客户端，不入库）。
    /// </summary>
    public string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    }

    /// <summary>
    /// 计算 Refresh Token 的 SHA-256 摘要（32 字节）。
    /// </summary>
    public byte[] HashRefreshToken(string refreshToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);
        return SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
    }

    /// <summary>
    /// 签发轻量级 HS256 JWT Access Token。
    /// </summary>
    public (string Token, DateTime ExpiresAt) IssueAccessToken(
        long userId,
        string userNo,
        string nickname,
        DateTime nowUtc)
    {
        var expiresAt = nowUtc.AddMinutes(_options.AccessTokenMinutes);
        var expUnix = new DateTimeOffset(expiresAt, TimeSpan.Zero).ToUnixTimeSeconds();
        var iatUnix = new DateTimeOffset(nowUtc, TimeSpan.Zero).ToUnixTimeSeconds();

        var headerJson = "{\"alg\":\"HS256\",\"typ\":\"JWT\"}";
        var payloadJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            sub = userId.ToString(),
            userNo,
            nickname,
            iss = _options.JwtIssuer,
            aud = _options.JwtAudience,
            iat = iatUnix,
            exp = expUnix
        });

        var headerB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadB64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signingInput = $"{headerB64}.{payloadB64}";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.JwtSigningKey));
        var signature = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        var sigB64 = Base64UrlEncode(signature);

        return ($"{signingInput}.{sigB64}", expiresAt);
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
