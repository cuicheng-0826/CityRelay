namespace CityRelay.Domain.Constants;

/// <summary>
/// 平台后台角色编码。
///
/// 注意：货主和司机属于业务身份，
/// 不属于平台后台角色。
/// </summary>
public static class PlatformRoleCodes
{
    /// <summary>
    /// 平台管理员。
    /// </summary>
    public const string PlatformAdmin = "PLATFORM_ADMIN";

    /// <summary>
    /// 平台审核员。
    /// </summary>
    public const string PlatformAuditor = "PLATFORM_AUDITOR";

    /// <summary>
    /// 全部平台后台角色编码。
    /// </summary>
    public static readonly IReadOnlyList<string> All =
    [
        PlatformAdmin,
        PlatformAuditor
    ];
}