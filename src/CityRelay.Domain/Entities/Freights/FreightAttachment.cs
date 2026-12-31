using CityRelay.Domain.Entities.Infrastructure;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Entities.Freights;

/// <summary>
/// 货源附件关联表。
/// 对应数据库表：FreightAttachments
/// </summary>
public class FreightAttachment
{
    public long Id { get; set; }

    public long FreightId { get; set; }

    public long FileId { get; set; }

    public FreightAttachmentType AttachmentType { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public Freight Freight { get; set; } = null!;

    public FileRecord File { get; set; } = null!;
}
