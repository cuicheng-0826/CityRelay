namespace CityRelay.Domain.Enums;

/// <summary>
/// 审核与审计操作人类型。
/// 对应 DriverAuditRecords.OperatorType、VehicleAuditRecords.OperatorType、
/// FreightAuditRecords.OperatorType（R3.1 CHECK：IN (1,2,3)）
/// 以及 AuditLogs.ActorType（R3.1 CHECK：IN (1,2,3)）。
/// </summary>
public enum AuditOperatorType : byte
{
    /// <summary>
    /// 普通用户（货主或司机）本人操作。
    /// </summary>
    NormalUser = 1,

    /// <summary>
    /// 平台后台管理员操作。
    /// </summary>
    PlatformAdmin = 2,

    /// <summary>
    /// 系统自动操作。
    /// </summary>
    System = 3
}
