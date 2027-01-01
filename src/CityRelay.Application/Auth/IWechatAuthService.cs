namespace CityRelay.Application.Auth;

/// <summary>
/// 微信小程序登录服务接口（DB01 身份体系）。
/// </summary>
public interface IWechatAuthService
{
    /// <summary>
    /// 以 <c>wx.login</c> 的 code 登录：身份存在则签发令牌，
    /// 不存在则自动创建用户与微信身份后签发令牌。
    /// </summary>
    Task<AuthTokenResponse> LoginAsync(
        WechatLoginRequest request,
        CancellationToken cancellationToken = default);
}
