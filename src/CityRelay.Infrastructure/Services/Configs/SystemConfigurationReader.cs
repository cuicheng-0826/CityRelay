using CityRelay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CityRelay.Infrastructure.Services.Configs;

/// <summary>
/// 系统配置读取器（供业务服务实时读取非秘密开关配置）。
/// </summary>
/// <remarks>
/// 无缓存：每次读取一次轻量查询。配置缺失、禁用或取值无法解析时按各开关的默认语义处理。
/// </remarks>
public sealed class SystemConfigurationReader
{
    /// <summary>
    /// 司机档案人工审核开关键的配置键。
    /// true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。
    /// </summary>
    public const string DriverProfileManualAuditKey =
        "DRIVER_PROFILE_MANUAL_AUDIT_ENABLED";

    /// <summary>
    /// 司机证件人工审核开关键的配置键。
    /// true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。
    /// </summary>
    public const string DriverCertificateManualAuditKey =
        "DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED";

    /// <summary>
    /// 车辆资料人工审核开关键的配置键。
    /// true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。
    /// </summary>
    public const string VehicleProfileManualAuditKey =
        "VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED";

    /// <summary>
    /// 车辆证件人工审核开关键的配置键。
    /// true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。
    /// </summary>
    public const string VehicleCertificateManualAuditKey =
        "VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED";

    /// <summary>
    /// 成交解除人工审核开关键的配置键。
    /// true=用户申请解除后进入待确认，需平台后台人工审核；
    /// false 或未配置=申请解除后系统自动确认解除（默认）。
    /// </summary>
    public const string DealCloseManualAuditKey =
        "DEAL_CLOSE_MANUAL_AUDIT_ENABLED";

    private readonly CityRelayDbContext _dbContext;

    public SystemConfigurationReader(CityRelayDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// 读取司机档案人工审核开关。
    /// 默认状态为关闭（自动审核通过）：配置行不存在、IsEnabled 为 false、
    /// 取值为 false/0 或无法解析时返回 false；仅取值为 true/1 且启用时返回 true。
    /// </summary>
    public Task<bool> IsDriverProfileManualAuditEnabledAsync(
        CancellationToken cancellationToken = default)
    {
        return IsBooleanSwitchEnabledAsync(
            DriverProfileManualAuditKey,
            cancellationToken);
    }

    /// <summary>
    /// 读取司机证件人工审核开关。
    /// 默认状态为关闭（自动审核通过）：配置行不存在、IsEnabled 为 false、
    /// 取值为 false/0 或无法解析时返回 false；仅取值为 true/1 且启用时返回 true。
    /// </summary>
    public Task<bool> IsDriverCertificateManualAuditEnabledAsync(
        CancellationToken cancellationToken = default)
    {
        return IsBooleanSwitchEnabledAsync(
            DriverCertificateManualAuditKey,
            cancellationToken);
    }

    /// <summary>
    /// 读取车辆资料人工审核开关。
    /// 默认状态为关闭（自动审核通过）：配置行不存在、IsEnabled 为 false、
    /// 取值为 false/0 或无法解析时返回 false；仅取值为 true/1 且启用时返回 true。
    /// </summary>
    public Task<bool> IsVehicleProfileManualAuditEnabledAsync(
        CancellationToken cancellationToken = default)
    {
        return IsBooleanSwitchEnabledAsync(
            VehicleProfileManualAuditKey,
            cancellationToken);
    }

    /// <summary>
    /// 读取车辆证件人工审核开关。
    /// 默认状态为关闭（自动审核通过）：配置行不存在、IsEnabled 为 false、
    /// 取值为 false/0 或无法解析时返回 false；仅取值为 true/1 且启用时返回 true。
    /// </summary>
    public Task<bool> IsVehicleCertificateManualAuditEnabledAsync(
        CancellationToken cancellationToken = default)
    {
        return IsBooleanSwitchEnabledAsync(
            VehicleCertificateManualAuditKey,
            cancellationToken);
    }

    /// <summary>
    /// 读取成交解除人工审核开关。
    /// 默认状态为关闭（自动确认解除）：配置行不存在、IsEnabled 为 false、
    /// 取值为 false/0 或无法解析时返回 false；仅取值为 true/1 且启用时返回 true。
    /// </summary>
    public Task<bool> IsDealCloseManualAuditEnabledAsync(
        CancellationToken cancellationToken = default)
    {
        return IsBooleanSwitchEnabledAsync(
            DealCloseManualAuditKey,
            cancellationToken);
    }

    private async Task<bool> IsBooleanSwitchEnabledAsync(
        string configKey,
        CancellationToken cancellationToken)
    {
        var value = await _dbContext.SystemConfigurations
            .AsNoTracking()
            .Where(x =>
                x.ConfigKey == configKey
                && x.IsEnabled)
            .Select(x => x.ConfigValue)
            .SingleOrDefaultAsync(cancellationToken);

        if (value is null)
        {
            return false;
        }

        var normalized = value.Trim();

        return normalized.Equals("true", StringComparison.OrdinalIgnoreCase)
            || normalized == "1";
    }
}
