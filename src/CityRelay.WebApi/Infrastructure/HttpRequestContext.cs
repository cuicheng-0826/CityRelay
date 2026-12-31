using System.Diagnostics;
using CityRelay.Application.Common;

namespace CityRelay.WebApi.Infrastructure;

/// <summary>
/// 基于 HTTP 请求的上下文实现。
/// TraceId 优先取当前 Activity 的 W3C TraceId，缺失时回退到请求 TraceIdentifier；
/// 两者均不可用时返回 null，由审计写入端生成新的链路标识。
/// </summary>
public sealed class HttpRequestContext : IRequestContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpRequestContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? TraceId
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;

            if (context is null)
            {
                return null;
            }

            var activityTraceId = Activity.Current?.TraceId.ToHexString();

            if (!string.IsNullOrWhiteSpace(activityTraceId))
            {
                return activityTraceId;
            }

            return string.IsNullOrWhiteSpace(context.TraceIdentifier)
                ? null
                : context.TraceIdentifier;
        }
    }

    public string? ClientIp
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            return context?.Connection.RemoteIpAddress?.ToString();
        }
    }

    public string? UserAgent
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;

            if (context is null)
            {
                return null;
            }

            var userAgent = context.Request.Headers.UserAgent.ToString();
            return string.IsNullOrWhiteSpace(userAgent) ? null : userAgent;
        }
    }
}
