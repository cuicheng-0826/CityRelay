namespace CityRelay.Domain.Enums;

/// <summary>
/// 平台后台角色状态。
/// 对应 Roles.IsEnabled（R3.1 中为 BIT，取值 1 启用、0 禁用）。
/// 后台角色不是货主/司机业务身份，仅用于平台管理操作。
/// </summary>
public enum BackendRoleStatus : byte
{
    /// <summary>
    /// 禁用。持有该角色的用户不得执行对应后台操作。
    /// </summary>
    Disabled = 0,

    /// <summary>
    /// 启用。
    /// </summary>
    Enabled = 1
}
