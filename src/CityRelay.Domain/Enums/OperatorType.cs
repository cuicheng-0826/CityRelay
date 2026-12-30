namespace CityRelay.Domain.Enums;

/// <summary>
/// 业务操作人类型。
/// 对应 QuotationRecords.OperatorType 与 FreightDealRecords.OperatorType
/// （R3.1 CHECK：IN (1,2,3,4)）。
/// </summary>
public enum OperatorType : byte
{
    /// <summary>
    /// 司机。
    /// </summary>
    Driver = 1,

    /// <summary>
    /// 货主。
    /// </summary>
    Shipper = 2,

    /// <summary>
    /// 系统自动操作。
    /// </summary>
    System = 3,

    /// <summary>
    /// 平台后台管理员。
    /// </summary>
    PlatformAdmin = 4
}
