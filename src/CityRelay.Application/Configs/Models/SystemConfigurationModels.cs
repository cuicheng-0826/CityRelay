namespace CityRelay.Application.Configs.Models;

/// <summary>
/// 创建系统配置请求。
/// </summary>
public sealed class CreateSystemConfigurationRequest
{
    /// <summary>
    /// 配置唯一键（大写字母、数字、下划线）。
    /// </summary>
    public string ConfigKey { get; init; } = string.Empty;

    /// <summary>
    /// 配置值；仅允许非秘密内容。
    /// </summary>
    public string? ConfigValue { get; init; }

    /// <summary>
    /// 配置分组。
    /// </summary>
    public string ConfigGroup { get; init; } = string.Empty;

    /// <summary>
    /// 配置说明。
    /// </summary>
    public string? ConfigDescription { get; init; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; init; } = true;
}

/// <summary>
/// 修改系统配置请求。
/// </summary>
public sealed class UpdateSystemConfigurationRequest
{
    /// <summary>
    /// 修改前读取到的 RowVersion。
    /// </summary>
    public byte[] RowVersion { get; init; } = [];

    /// <summary>
    /// 配置值；仅允许非秘密内容。
    /// </summary>
    public string? ConfigValue { get; init; }

    /// <summary>
    /// 配置分组。
    /// </summary>
    public string ConfigGroup { get; init; } = string.Empty;

    /// <summary>
    /// 配置说明。
    /// </summary>
    public string? ConfigDescription { get; init; }

    /// <summary>
    /// 是否启用。
    /// </summary>
    public bool IsEnabled { get; init; }
}

/// <summary>
/// 系统配置查询请求。
/// </summary>
public sealed class SystemConfigurationQueryRequest
{
    /// <summary>
    /// 配置分组筛选。
    /// </summary>
    public string? ConfigGroup { get; init; }

    /// <summary>
    /// 启用状态筛选。
    /// </summary>
    public bool? IsEnabled { get; init; }

    /// <summary>
    /// 关键字，匹配配置键或配置说明。
    /// </summary>
    public string? Keyword { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}

/// <summary>
/// 系统配置详情。
/// </summary>
public sealed class SystemConfigurationDto
{
    public long Id { get; init; }

    public string ConfigKey { get; init; } = string.Empty;

    public string? ConfigValue { get; init; }

    public string ConfigGroup { get; init; } = string.Empty;

    public string? ConfigDescription { get; init; }

    public bool IsEnabled { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public long? UpdatedByUserId { get; init; }

    public byte[] RowVersion { get; init; } = [];
}

/// <summary>
/// 系统配置分页查询结果。
/// </summary>
public sealed class SystemConfigurationPageDto
{
    public IReadOnlyList<SystemConfigurationDto> Items { get; init; }
        = Array.Empty<SystemConfigurationDto>();

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}
