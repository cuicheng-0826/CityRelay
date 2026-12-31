using CityRelay.Application.Freights.Models;

namespace CityRelay.Application.Freights;

/// <summary>
/// 货源附件服务。
/// </summary>
public interface IFreightAttachmentService
{
    /// <summary>
    /// 添加货源附件。
    /// </summary>
    Task<long> AddAsync(
        long publisherUserId,
        long freightId,
        AddFreightAttachmentRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 移除货源附件。
    /// </summary>
    Task RemoveAsync(
        long publisherUserId,
        long freightId,
        long attachmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询货源附件列表。
    /// </summary>
    Task<IReadOnlyList<FreightAttachmentDto>> GetListAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default);
}
