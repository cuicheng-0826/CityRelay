namespace CityRelay.Domain.Enums;

/// <summary>
/// 个人用户账户状态。
/// 对应 Users.UserStatus（R3.1 CHECK：IN (1,2,3)）。
/// </summary>
public enum UserStatus : byte
{
    /// <summary>
    /// 正常。允许登录与执行业务操作。
    /// </summary>
    Normal = 1,

    /// <summary>
    /// 禁用。禁止登录，且不得继续执行受保护业务操作。
    /// </summary>
    Disabled = 2,

    /// <summary>
    /// 已注销。账户不可再登录，业务资料保留但不再对外可见。
    /// </summary>
    Cancelled = 3
}
