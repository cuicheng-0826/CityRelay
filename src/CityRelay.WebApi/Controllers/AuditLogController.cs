using CityRelay.Application.Audits;
using CityRelay.Application.Audits.Models;
using CityRelay.Domain.Enums;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 审计日志查询接口（DB13）。
/// 审计日志只新增，本控制器仅提供受权限约束的查询能力。
/// </summary>
[ApiController]
[Route("api/audit-logs")]
public sealed class AuditLogController : CityRelayControllerBase
{
    private readonly IAuditLogService _auditLogService;
    private readonly CurrentUserContext _currentUser;

    public AuditLogController(
        IAuditLogService auditLogService,
        CurrentUserContext currentUser)
    {
        _auditLogService = auditLogService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 分页查询审计日志（仅平台管理员或平台审核员）。
    /// </summary>
    [HttpGet]
    public Task<ActionResult<AuditLogPageDto>> Query(
        [FromQuery] string? traceId,
        [FromQuery] long? actorUserId,
        [FromQuery] AuditOperatorType? actorType,
        [FromQuery] string? moduleCode,
        [FromQuery] string? actionCode,
        [FromQuery] string? resourceType,
        [FromQuery] string? resourceId,
        [FromQuery] AuditActionResult? actionResult,
        [FromQuery] DateTime? createdFrom,
        [FromQuery] DateTime? createdTo,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _auditLogService.QueryAsync(
                userId,
                new AuditLogQueryRequest
                {
                    TraceId = traceId,
                    ActorUserId = actorUserId,
                    ActorType = actorType,
                    ModuleCode = moduleCode,
                    ActionCode = actionCode,
                    ResourceType = resourceType,
                    ResourceId = resourceId,
                    ActionResult = actionResult,
                    CreatedFrom = createdFrom,
                    CreatedTo = createdTo,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                },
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
