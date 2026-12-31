using CityRelay.Application.Audits.Models;

namespace CityRelay.Application.Audits;

/// <summary>
/// 审计日志查询服务（DB13）。
/// 审计日志只新增，本服务仅提供受权限约束的查询能力。
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// 分页查询审计日志。仅平台管理员与平台审核员可执行。
    /// </summary>
    Task<AuditLogPageDto> QueryAsync(
        long operatorUserId,
        AuditLogQueryRequest request,
        CancellationToken cancellationToken = default);
}
