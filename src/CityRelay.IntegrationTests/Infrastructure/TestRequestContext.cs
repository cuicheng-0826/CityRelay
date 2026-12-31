using CityRelay.Application.Common;

namespace CityRelay.IntegrationTests.Infrastructure;

/// <summary>
/// 测试用请求上下文。
/// 每次实例默认生成独立 TraceId，便于断言审计日志的链路标识。
/// </summary>
public sealed class TestRequestContext : IRequestContext
{
    public TestRequestContext(
        string? traceId = null,
        string? clientIp = "127.0.0.1",
        string? userAgent = "MSTest")
    {
        TraceId = traceId ?? Guid.NewGuid().ToString("N");
        ClientIp = clientIp;
        UserAgent = userAgent;
    }

    public string? TraceId { get; }

    public string? ClientIp { get; }

    public string? UserAgent { get; }
}
