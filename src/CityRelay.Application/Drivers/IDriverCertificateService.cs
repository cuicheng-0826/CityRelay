using CityRelay.Application.Drivers.Models;

namespace CityRelay.Application.Drivers;

/// <summary>
/// 司机证件管理服务。
/// </summary>
public interface IDriverCertificateService
{
    /// <summary>
    /// 新增司机证件当前版本。
    /// 同一司机、同一证件类型只允许一个当前版本。
    /// </summary>
    Task<long> CreateAsync(
        long userId,
        long driverId,
        CreateDriverCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 修改未提交或审核拒绝的当前版本证件。
    /// </summary>
    Task UpdateAsync(
        long userId,
        long certificateId,
        UpdateDriverCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 证件换发：保留旧版本并新增当前版本。
    /// </summary>
    Task<long> CreateNewVersionAsync(
        long userId,
        long certificateId,
        CreateDriverCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 提交证件审核。
    /// </summary>
    Task SubmitAuditAsync(
        long userId,
        long certificateId,
        byte[] rowVersion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核通过证件。
    /// </summary>
    Task ApproveAsync(
        long auditorUserId,
        long certificateId,
        ReviewDriverCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 审核拒绝证件。必须填写审核意见。
    /// </summary>
    Task RejectAsync(
        long auditorUserId,
        long certificateId,
        ReviewDriverCertificateRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询证件详情。仅允许证件所属司机本人访问。
    /// </summary>
    Task<DriverCertificateDto?> GetByIdAsync(
        long userId,
        long certificateId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询司机全部证件版本。
    /// 包含当前版本和历史版本。
    /// </summary>
    Task<DriverCertificateListDto?> GetByDriverAsync(
        long userId,
        long driverId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询司机证件人工审核开关状态与当前待审核数量。
    /// 要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<DriverCertificateToggleStateDto> GetToggleStateAsync(
        long auditorUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 一键自动通过全部存量待审核司机证件（仅当前版本）。
    /// 仅当人工审核开关未启用时允许执行；要求操作人持有 DRIVER_AUDIT 权限。
    /// </summary>
    Task<AutoApprovePendingCertificatesResultDto> AutoApprovePendingAsync(
        long operatorUserId,
        CancellationToken cancellationToken = default);
}
