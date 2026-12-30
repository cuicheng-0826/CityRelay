using CityRelay.Application.Drivers.Models;

namespace CityRelay.Application.Drivers;

/// <summary>
/// 司机报价资格判定服务。
/// </summary>
public interface IDriverQualificationService
{
    /// <summary>
    /// 判定指定用户是否满足司机报价资格。
    /// 返回逐项判定依据。
    /// </summary>
    Task<DriverQualificationDto> EvaluateAsync(
        long userId,
        CancellationToken cancellationToken = default);
}
