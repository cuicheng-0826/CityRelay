namespace CityRelay.Domain.Enums;

/// <summary>
/// 货源业务状态。
/// </summary>
public enum FreightStatus : byte
{
    Draft = 1,
    PendingAudit = 2,
    Recruiting = 3,
    Paused = 4,
    Offline = 5,
    Expired = 6,
    Dealed = 7
}