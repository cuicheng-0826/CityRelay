using CityRelay.Application.Auth;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IWechatAuthService _wechatAuthService;
    private readonly CurrentUserContext _currentUser;

    public AuthController(
        IAuthService authService,
        IWechatAuthService wechatAuthService,
        CurrentUserContext currentUser)
    {
        _authService = authService;
        _wechatAuthService = wechatAuthService;
        _currentUser = currentUser;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthTokenResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var enriched = request with
            {
                ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            };
            var result = await _authService.RegisterAsync(enriched, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthTokenResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var enriched = request with
            {
                ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            };
            var result = await _authService.LoginAsync(enriched, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// 后台管理专用登录。
    /// 除账户正常外，还要求账号至少持有一个经启用角色获得的启用权限；
    /// 无后台权限的账号返回 403，不创建登录会话。
    /// </summary>
    [AllowAnonymous]
    [HttpPost("admin/login")]
    public async Task<ActionResult<AuthTokenResponse>> AdminLogin(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var enriched = request with
            {
                ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            };
            var result = await _authService.AdminLoginAsync(enriched, cancellationToken);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// 微信小程序登录：以 wx.login 的 code 换取身份并签发令牌。
    /// 身份不存在时自动注册（昵称可选，缺省自动生成）。
    /// </summary>
    [AllowAnonymous]
    [HttpPost("wechat/login")]
    public async Task<ActionResult<AuthTokenResponse>> WechatLogin(
        [FromBody] WechatLoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var enriched = request with
            {
                ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            };
            var result = await _wechatAuthService.LoginAsync(enriched, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthTokenResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var enriched = request with
            {
                ClientIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            };
            var result = await _authService.RefreshAsync(enriched, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>
    /// 退出登录。
    /// 退出主体一律取自令牌，客户端不得指定其他用户。
    /// </summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        if (userId is null)
        {
            return Unauthorized(new { message = "调用者身份无效。" });
        }

        await _authService.LogoutAsync(
            request with { UserId = userId.Value },
            cancellationToken);

        return NoContent();
    }
}
