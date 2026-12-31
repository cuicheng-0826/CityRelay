namespace CityRelay.Domain.Enums;

/// <summary>
/// 货源附件类型。
/// 对应 FreightAttachments.AttachmentType（R3.1 CHECK：IN (1,2)）。
/// </summary>
public enum FreightAttachmentType : byte
{
    /// <summary>
    /// 货物图片。
    /// </summary>
    CargoImage = 1,

    /// <summary>
    /// 其他资料。
    /// </summary>
    OtherAttachment = 2
}
