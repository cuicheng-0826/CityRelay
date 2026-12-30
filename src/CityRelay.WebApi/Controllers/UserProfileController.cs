using CityRelay.Application.Users;
using CityRelay.Application.Users.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 当前登录用户的资料与登录身份管理接口（DB01）。
/// </summary>
[ApiController]
[Route("api/users/me")]
public sealed class UserProfileController : CityRelayControllerBase
{
    private readonly IUserProfileService _userProfileService;
    private readonly CurrentUserContext _currentUser;

    public UserProfileController(
        IUserProfileService userProfileService,
        CurrentUserContext currentUser)
    {
        _userProfileService = userProfileService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 查询本人资料。
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<UserProfileDto>> GetProfile(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var profile = await _userProfileService.GetProfileAsync(
            userId,
            cancellationToken);

        if (profile is null)
        {
            return NotFound(new { message = "用户不存在。" });
        }

        return Ok(profile);
    }

    /// <summary>
    /// 修改本人资料。
    /// </summary>
    [HttpPut]
    public async Task<ActionResult<UserProfileDto>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _userProfileService.UpdateProfileAsync(
                userId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人已绑定的登录身份。
    /// </summary>
    [HttpGet("identities")]
    public async Task<ActionResult<IReadOnlyList<UserIdentityDto>>> GetIdentities(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _userProfileService.GetIdentitiesAsync(userId, cancellationToken));
    }

    /// <summary>
    /// 绑定新的登录身份。
    /// </summary>
    [HttpPost("identities")]
    public async Task<ActionResult<UserIdentityDto>> BindIdentity(
        [FromBody] BindIdentityRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _userProfileService.BindIdentityAsync(
                userId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 解绑登录身份。
    /// </summary>
    [HttpDelete("identities/{identityId:long}")]
    public async Task<ActionResult> UnbindIdentity(
        long identityId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _userProfileService.UnbindIdentityAsync(
                userId,
                identityId,
                cancellationToken));
    }

    /// <summary>
    /// 注销本人账户。
    /// </summary>
    [HttpPost("deactivate")]
    public async Task<ActionResult> Deactivate(
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _userProfileService.DeactivateAccountAsync(
                userId,
                cancellationToken));
    }

    private long RequireUserId()
    {
        var userId = _currentUser.UserId;

        if (userId is null)
        {
            throw new InvalidOperationException("调用者身份无效。");
        }

        return userId.Value;
    }
}
