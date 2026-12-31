using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 货源附件接口（DB06）。
/// </summary>
[ApiController]
[Route("api/freight-attachments")]
public sealed class FreightAttachmentController : CityRelayControllerBase
{
    private readonly IFreightAttachmentService _attachmentService;
    private readonly CurrentUserContext _currentUser;

    public FreightAttachmentController(
        IFreightAttachmentService attachmentService,
        CurrentUserContext currentUser)
    {
        _attachmentService = attachmentService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 添加货源附件。文件必须属于当前操作者且分类匹配。
    /// </summary>
    [HttpPost("{freightId:long}")]
    public async Task<ActionResult<long>> Add(
        long freightId,
        [FromBody] AddFreightAttachmentRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var attachmentId = await ExecuteAsync(() =>
            _attachmentService.AddAsync(
                userId,
                freightId,
                request,
                cancellationToken));

        return attachmentId;
    }

    /// <summary>
    /// 移除货源附件，只解除关联，不删除文件记录。
    /// </summary>
    [HttpDelete("{freightId:long}/{attachmentId:long}")]
    public async Task<ActionResult> Remove(
        long freightId,
        long attachmentId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return await ExecuteAsync(() =>
            _attachmentService.RemoveAsync(
                userId,
                freightId,
                attachmentId,
                cancellationToken));
    }

    /// <summary>
    /// 查询本人货源的附件列表。
    /// </summary>
    [HttpGet("{freightId:long}")]
    public async Task<ActionResult<IReadOnlyList<FreightAttachmentDto>>>
        GetList(
            long freightId,
            CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        var result = await _attachmentService.GetListAsync(
            userId,
            freightId,
            cancellationToken);

        return Ok(result);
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
