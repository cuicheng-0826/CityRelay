using System.Text;
using CityRelay.Infrastructure.Security;
using Microsoft.IdentityModel.Tokens;

namespace CityRelay.WebApi.Infrastructure;

/// <summary>
/// JWT 令牌校验参数工厂。
/// </summary>
/// <remarks>
/// 签发端为 SecurityCryptoService.IssueAccessToken，
/// 校验端必须使用完全一致的密钥字节、算法、签发方与接收方，
/// 因此这里把校验参数集中为唯一来源，管道与测试共用。
/// </remarks>
public static class JwtTokenValidationFactory
{
    /// <summary>
    /// 构造令牌校验参数。
    /// </summary>
    public static TokenValidationParameters Create(
        SecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.JwtIssuer,
            ValidateAudience = true,
            ValidAudience = options.JwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(options.JwtSigningKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    }
}
