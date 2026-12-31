using CityRelay.Application.Freights;
using CityRelay.Application.Freights.Models;
using CityRelay.Domain.Entities.Freights;
using CityRelay.Domain.Enums;
using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Freights;

/// <summary>
/// 货源附件服务实现（DB06）。
/// </summary>
public sealed class FreightAttachmentService : IFreightAttachmentService
{
    private readonly CityRelayDbContext _dbContext;

    public FreightAttachmentService(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> AddAsync(
        long publisherUserId,
        long freightId,
        AddFreightAttachmentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.FileId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        if (!Enum.IsDefined(request.AttachmentType))
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        if (request.SortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request));
        }

        var freight = await _dbContext.Freights
            .SingleOrDefaultAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (freight is null)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        if (freight.FreightStatus == FreightStatus.Dealed)
        {
            throw new InvalidOperationException("已成交货源不允许维护附件。");
        }

        await EnsureFileUsableAsync(
            publisherUserId,
            request.FileId,
            request.AttachmentType,
            cancellationToken);

        var hasAttachment = await _dbContext.FreightAttachments
            .AnyAsync(
                x => x.FreightId == freightId && x.FileId == request.FileId,
                cancellationToken);

        if (hasAttachment)
        {
            throw new InvalidOperationException(
                "该文件已关联到本货源，不能重复添加。");
        }

        var attachment = new FreightAttachment
        {
            FreightId = freightId,
            FileId = request.FileId,
            AttachmentType = request.AttachmentType,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.FreightAttachments.Add(attachment);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // UQ_FreightAttachments_Freight_File 唯一约束兜底并发添加。
            throw new InvalidOperationException(
                "该文件已关联到本货源，不能重复添加。");
        }

        return attachment.Id;
    }

    public async Task RemoveAsync(
        long publisherUserId,
        long freightId,
        long attachmentId,
        CancellationToken cancellationToken = default)
    {
        if (attachmentId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(attachmentId));
        }

        var ownsFreight = await _dbContext.Freights
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (!ownsFreight)
        {
            throw new KeyNotFoundException("货源不存在或无权操作。");
        }

        var attachment = await _dbContext.FreightAttachments
            .SingleOrDefaultAsync(
                x => x.Id == attachmentId && x.FreightId == freightId,
                cancellationToken);

        if (attachment is null)
        {
            throw new KeyNotFoundException("货源附件不存在。");
        }

        // 只解除关联，不删除文件记录。
        _dbContext.FreightAttachments.Remove(attachment);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FreightAttachmentDto>> GetListAsync(
        long publisherUserId,
        long freightId,
        CancellationToken cancellationToken = default)
    {
        var ownsFreight = await _dbContext.Freights
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == freightId && x.PublisherUserId == publisherUserId,
                cancellationToken);

        if (!ownsFreight)
        {
            return [];
        }

        return await _dbContext.FreightAttachments
            .AsNoTracking()
            .Where(x => x.FreightId == freightId)
            .OrderBy(x => x.AttachmentType)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .Select(x => new FreightAttachmentDto
            {
                Id = x.Id,
                FreightId = x.FreightId,
                FileId = x.FileId,
                AttachmentType = x.AttachmentType,
                SortOrder = x.SortOrder,
                CreatedAt = x.CreatedAt,
                OriginalFileName = x.File.OriginalFileName,
                ContentType = x.File.ContentType,
                FileSize = x.File.FileSize
            })
            .ToListAsync(cancellationToken);
    }

    private async Task EnsureFileUsableAsync(
        long userId,
        long fileId,
        FreightAttachmentType attachmentType,
        CancellationToken cancellationToken)
    {
        var expectedCategory = attachmentType == FreightAttachmentType.CargoImage
            ? FileCategory.FreightImage
            : FileCategory.FreightAttachment;

        var file = await _dbContext.FileRecords
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == fileId, cancellationToken);

        if (file is null)
        {
            throw new KeyNotFoundException("附件文件不存在。");
        }

        if (file.FileCategory != expectedCategory)
        {
            throw new InvalidOperationException("附件文件分类与货源附件类型不匹配。");
        }

        if (file.FileStatus != FileStatus.Active || file.DeletedAt.HasValue)
        {
            throw new InvalidOperationException("附件文件状态不可用。");
        }

        if (file.UploadedByUserId != userId)
        {
            throw new InvalidOperationException(
                "附件文件不属于当前操作者。");
        }
    }
}
