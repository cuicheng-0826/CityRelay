using CityRelay.Domain.Enums;

namespace CityRelay.Application.Freights.Models;

/// <summary>
/// 添加货源附件请求。
/// </summary>
public sealed class AddFreightAttachmentRequest
{
    public long FileId { get; init; }

    public FreightAttachmentType AttachmentType { get; init; }

    public int SortOrder { get; init; }
}

/// <summary>
/// 货源附件 DTO。
/// </summary>
public sealed class FreightAttachmentDto
{
    public long Id { get; init; }

    public long FreightId { get; init; }

    public long FileId { get; init; }

    public FreightAttachmentType AttachmentType { get; init; }

    public int SortOrder { get; init; }

    public DateTime CreatedAt { get; init; }

    public string? OriginalFileName { get; init; }

    public string? ContentType { get; init; }

    public long FileSize { get; init; }
}
