namespace CityRelay.Domain.Enums;

/// <summary>
/// 审计操作结果。
/// 对应 AuditLogs.ActionResult（R3.1 CHECK：IN (1,2)）。
/// </summary>
public enum AuditActionResult : byte
{
    /// <summary>
    /// 成功。
    /// </summary>
    Success = 1,

    /// <summary>
    /// 失败。
    /// </summary>
    Failure = 2
}
