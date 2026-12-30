using CityRelay.Application.Users.Models;

namespace CityRelay.Application.Users;

/// <summary>
/// 用户资料与登录身份管理服务（DB01）。
/// </summary>
public interface IUserProfileService
{
    /// <summary>
    /// 查询用户资料。
    /// </summary>
    Task<UserProfileDto?> GetProfileAsync(
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改用户资料（昵称、头像）。
    /// </summary>
    Task<UserProfileDto> UpdateProfileAsync(
        long userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 绑定新的登录身份。
    /// </summary>
    Task<UserIdentityDto> BindIdentityAsync(
        long userId,
        BindIdentityRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 解绑登录身份。用户必须至少保留一个可登录身份。
    /// </summary>
    Task UnbindIdentityAsync(
        long userId,
        long identityId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询本人已绑定的登录身份列表。
    /// </summary>
    Task<IReadOnlyList<UserIdentityDto>> GetIdentitiesAsync(
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 注销账户。注销后禁止登录并撤销全部会话，但保留登录身份绑定，
    /// 以免同一身份被用于重复注册新账户。
    /// </summary>
    Task DeactivateAccountAsync(
        long userId,
        CancellationToken cancellationToken = default);
}
