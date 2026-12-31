namespace CityRelay.Application.Auth;

/// <summary>
/// 用户与身份认证服务接口（DB01）。
/// </summary>
public interface IAuthService
{
    Task<AuthTokenResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthTokenResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 后台管理专用登录：在账户正常的前提下，要求账号至少持有
    /// 一个经启用角色获得的启用权限，否则拒绝登录（<see cref="UnauthorizedAccessException"/>）。
    /// </summary>
    Task<AuthTokenResponse> AdminLoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthTokenResponse> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        LogoutRequest request,
        CancellationToken cancellationToken = default);
}
