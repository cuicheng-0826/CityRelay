using System.Security.Claims;

namespace CityRelay.WebApi.Infrastructure;

/// <summary>
/// 从当前请求的 JWT 令牌中读取调用者身份。
/// 令牌由 SecurityCryptoService 签发，sub 为用户主键字符串。
/// </summary>
public sealed class CurrentUserContext
{
    /// <summary>
    /// 用户主键声明名。
    /// </summary>
    public const string SubjectClaimType = "sub";

    /// <summary>
    /// 用户业务编号声明名。
    /// </summary>
    public const string UserNoClaimType = "userNo";

    /// <summary>
    /// 用户昵称声明名。
    /// </summary>
    public const string NicknameClaimType = "nickname";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// 当前调用者用户主键。未认证时返回 null。
    /// </summary>
    public long? UserId => TryGetUserId(_httpContextAccessor.HttpContext?.User);

    /// <summary>
    /// 当前调用者用户业务编号。
    /// </summary>
    public string? UserNo =>
        Find(_httpContextAccessor.HttpContext?.User, UserNoClaimType);

    /// <summary>
    /// 当前调用者昵称。
    /// </summary>
    public string? Nickname =>
        Find(_httpContextAccessor.HttpContext?.User, NicknameClaimType);

    /// <summary>
    /// 尝试从主体中解析用户主键。
    /// </summary>
    public static long? TryGetUserId(ClaimsPrincipal? principal)
    {
        var raw = Find(principal, SubjectClaimType)
            ?? Find(principal, ClaimTypes.NameIdentifier);

        if (raw is null)
        {
            return null;
        }

        return long.TryParse(raw, out var userId) && userId > 0
            ? userId
            : null;
    }

    private static string? Find(ClaimsPrincipal? principal, string claimType)
    {
        return principal?.FindFirst(claimType)?.Value;
    }
}
