using CityRelay.Application.Configs;
using CityRelay.Application.Configs.Models;
using CityRelay.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace CityRelay.WebApi.Controllers;

/// <summary>
/// 系统配置管理接口（DB13）。
/// </summary>
[ApiController]
[Route("api/system-configs")]
public sealed class SystemConfigController : CityRelayControllerBase
{
    private readonly ISystemConfigurationService _configurationService;
    private readonly CurrentUserContext _currentUser;

    public SystemConfigController(
        ISystemConfigurationService configurationService,
        CurrentUserContext currentUser)
    {
        _configurationService = configurationService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// 创建系统配置（仅平台管理员）。
    /// </summary>
    [HttpPost]
    public Task<ActionResult<SystemConfigurationDto>> Create(
        [FromBody] CreateSystemConfigurationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _configurationService.CreateAsync(userId, request, cancellationToken));
    }

    /// <summary>
    /// 修改系统配置（仅平台管理员，RowVersion 并发控制）。
    /// </summary>
    [HttpPut("{configurationId:long}")]
    public Task<ActionResult<SystemConfigurationDto>> Update(
        long configurationId,
        [FromBody] UpdateSystemConfigurationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _configurationService.UpdateAsync(
                userId,
                configurationId,
                request,
                cancellationToken));
    }

    /// <summary>
    /// 查询单条系统配置（平台管理员或平台审核员）。
    /// </summary>
    [HttpGet("{configurationId:long}")]
    public Task<ActionResult<SystemConfigurationDto>> Get(
        long configurationId,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _configurationService.GetAsync(userId, configurationId, cancellationToken));
    }

    /// <summary>
    /// 分页查询系统配置（平台管理员或平台审核员）。
    /// </summary>
    [HttpGet]
    public Task<ActionResult<SystemConfigurationPageDto>> GetList(
        [FromQuery] string? configGroup,
        [FromQuery] bool? isEnabled,
        [FromQuery] string? keyword,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();

        return ExecuteAsync(() =>
            _configurationService.GetListAsync(
                userId,
                new SystemConfigurationQueryRequest
                {
                    ConfigGroup = configGroup,
                    IsEnabled = isEnabled,
                    Keyword = keyword,
                    PageNumber = pageNumber,
                    PageSize = pageSize
                },
                cancellationToken));
    }

    private long RequireUserId()
    {
        var userId = _currentUser.UserId;

        if (userId is null)
        {
            throw new InvalidOperationException("调用者身份无效。");
        }

        return userId.Value;
    }
}
