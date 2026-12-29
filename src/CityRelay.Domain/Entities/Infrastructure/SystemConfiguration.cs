using CityRelay.Domain.Entities.Users;

namespace CityRelay.Domain.Entities.Infrastructure;

/// <summary>
/// 非秘密系统配置。
/// 对应数据库表：SystemConfigurations
/// </summary>
public class SystemConfiguration
{
    public long Id { get; set; }

    public string ConfigKey { get; set; } = null!;

    public string? ConfigValue { get; set; }

    public string ConfigGroup { get; set; } = null!;

    public string? ConfigDescription { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long? UpdatedByUserId { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public User? UpdatedByUser { get; set; }
}
