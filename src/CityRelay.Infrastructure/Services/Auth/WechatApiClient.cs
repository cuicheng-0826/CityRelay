using System.Net.Http.Json;
using CityRelay.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace CityRelay.Infrastructure.Services.Auth;

/// <summary>
/// 微信 jscode2session 调用结果。
/// </summary>
public sealed record WechatSessionResult(
    int ErrCode,
    string? ErrMsg,
    string? OpenId,
    string? SessionKey,
    string? UnionId);

/// <summary>
/// 微信登录凭据交换客户端抽象（便于测试替换）。
/// </summary>
public interface IWechatApiClient
{
    Task<WechatSessionResult> CodeToSessionAsync(
        string code,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 默认实现：调用微信 <c>sns/jscode2session</c> 接口。
/// </summary>
public sealed class WechatApiClient : IWechatApiClient
{
    private readonly HttpClient _httpClient;
    private readonly WechatLoginOptions _options;

    public WechatApiClient(
        HttpClient httpClient,
        IOptions<SecurityOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value.Wechat;
    }

    public async Task<WechatSessionResult> CodeToSessionAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var url = $"sns/jscode2session?appid={Uri.EscapeDataString(_options.AppId)}"
                  + $"&secret={Uri.EscapeDataString(_options.AppSecret)}"
                  + $"&js_code={Uri.EscapeDataString(code)}"
                  + "&grant_type=authorization_code";

        using var response = await _httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var payload = await response.Content
            .ReadFromJsonAsync<JsCode2SessionPayload>(cancellationToken);

        if (payload is null)
        {
            return new WechatSessionResult(-1, "微信接口响应为空", null, null, null);
        }

        return new WechatSessionResult(
            payload.ErrCode ?? 0,
            payload.ErrMsg,
            payload.OpenId,
            payload.SessionKey,
            payload.UnionId);
    }

    private sealed class JsCode2SessionPayload
    {
        public string? OpenId { get; set; }
        public string? SessionKey { get; set; }
        public string? UnionId { get; set; }
        public int? ErrCode { get; set; }
        public string? ErrMsg { get; set; }
    }
}
