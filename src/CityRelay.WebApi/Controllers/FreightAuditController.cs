using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 货源上架与审核历史接口（DB06）。
/// 取消管理员审核后，仅保留本人货源的历史记录查询；上架由发布人通过货源状态变更接口自行完成。
/// </summary>
[ApiController]
[Route("api/freight-audits")]
public sealed class FreightAuditController : CityRelayControllerBase
{
    private readonly IFreightAuditService _auditService;
    private readonly CurrentUserContext _currentUser;

    public FreightAuditController(
        IFreightAuditService auditService,
        CurrentUserContext currentUser)
    {
        _auditService = auditService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 查询本人货源的上架与审核历史。
    /// </summary>
    [HttpGet("{freightId:long}/history")]
    public async Task<ActionResult<IReadOnlyList<FreightAuditRecordDto>>>
        GetHistory(
            long freightId,
            CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId
            ?? throw new InvalidOperationException("调用者身份无效。");

        var result = await _auditService.GetAuditHistoryAsync(
            userId,
            freightId,
            cancellationToken);

        return Ok(result);
    }
}
