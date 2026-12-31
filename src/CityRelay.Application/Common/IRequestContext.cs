namespace CityRelay.Application.Common;

/// <summary>
/// 当前请求上下文。
/// 为审计日志提供链路标识、客户端 IP 与客户端标识。
/// </summary>
/// <remarks>
/// Web API 层由 HTTP 请求上下文实现；
/// 后台任务或直接服务调用由实现方提供或返回 null，由审计写入端生成新的 TraceId。
/// </remarks>
public interface IRequestContext
{
    /// <summary>
    /// 请求或任务链路标识。
    /// </summary>
    string? TraceId { get; }

    /// <summary>
    /// 客户端 IP。
    /// </summary>
    string? ClientIp { get; }

    /// <summary>
    /// 客户端标识（User-Agent）。
    /// </summary>
    string? UserAgent { get; }
}
