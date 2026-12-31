using System.Text.RegularExpressions;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 系统配置业务规则（DB13）。
/// 覆盖配置键/分组/取值格式校验与秘密凭据拦截。
/// </summary>
public static class SystemConfigurationRules
{
    /// <summary>
    /// ConfigKey 最大长度。
    /// </summary>
    public const int ConfigKeyMaxLength = 100;

    /// <summary>
    /// ConfigGroup 最大长度。
    /// </summary>
    public const int ConfigGroupMaxLength = 50;

    /// <summary>
    /// ConfigValue 最大长度。
    /// </summary>
    public const int ConfigValueMaxLength = 2000;

    /// <summary>
    /// ConfigDescription 最大长度。
    /// </summary>
    public const int ConfigDescriptionMaxLength = 500;

    /// <summary>
    /// 命中秘密规则时的统一提示。
    /// </summary>
    public const string SecretNotAllowedMessage = "禁止在系统配置中保存秘密凭据。";

    private static readonly Regex ConfigKeyPattern =
        new("^[A-Z][A-Z0-9_]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] ForbiddenKeyFragments =
    [
        "SECRET",
        "PASSWORD",
        "PASSWD",
        "PWD",
        "TOKEN",
        "PRIVATEKEY",
        "PRIVATE_KEY",
        "CONNECTIONSTRING",
        "CONNECTION_STRING",
        "APIKEY",
        "API_KEY",
        "ACCESSKEY",
        "ACCESS_KEY",
        "CREDENTIAL",
        "SHAREDACCESSKEY"
    ];

    private static readonly Regex[] SecretValuePatterns =
    [
        // key=value 形式的敏感赋值，例如 password=...、token=...、api_key=...
        new(
            @"(?i)\b(password|passwd|pwd|secret|token|private_?key|api_?key|access_?key|accountkey|sharedaccesskey)\s*=",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // Bearer 令牌
        new(
            @"(?i)\bbearer\s+[A-Za-z0-9\-._~+/]+=*",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // JWT 三段式结构
        new(
            @"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // PEM 私钥
        new(
            @"-----BEGIN [A-Z0-9 ]*PRIVATE KEY-----",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // 数据库连接字符串片段
        new(
            @"(?i)\b(server|data\s+source|initial\s+catalog|user\s+id|uid)\s*=",
            RegexOptions.Compiled | RegexOptions.CultureInvariant)
    ];

    /// <summary>
    /// 规范化并校验配置键（大写字母、数字、下划线，且以大写字母开头）。
    /// </summary>
    public static string NormalizeConfigKey(string? configKey)
    {
        if (string.IsNullOrWhiteSpace(configKey))
        {
            throw new ArgumentException("配置键不能为空。");
        }

        var normalized = configKey.Trim();

        if (normalized.Length > ConfigKeyMaxLength)
        {
            throw new ArgumentException(
                $"配置键长度不能超过 {ConfigKeyMaxLength} 个字符。");
        }

        if (!ConfigKeyPattern.IsMatch(normalized))
        {
            throw new ArgumentException(
                "配置键只能包含大写字母、数字和下划线，且必须以大写字母开头。");
        }

        return normalized;
    }

    /// <summary>
    /// 规范化并校验配置分组。
    /// </summary>
    public static string NormalizeConfigGroup(string? configGroup)
    {
        if (string.IsNullOrWhiteSpace(configGroup))
        {
            throw new ArgumentException("配置分组不能为空。");
        }

        var normalized = configGroup.Trim();

        if (normalized.Length > ConfigGroupMaxLength)
        {
            throw new ArgumentException(
                $"配置分组长度不能超过 {ConfigGroupMaxLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 规范化配置值；空白值按无值处理。
    /// </summary>
    public static string? NormalizeConfigValue(string? configValue)
    {
        if (string.IsNullOrWhiteSpace(configValue))
        {
            return null;
        }

        var normalized = configValue.Trim();

        if (normalized.Length > ConfigValueMaxLength)
        {
            throw new ArgumentException(
                $"配置值长度不能超过 {ConfigValueMaxLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 规范化配置说明；空白说明按无值处理。
    /// </summary>
    public static string? NormalizeConfigDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();

        if (normalized.Length > ConfigDescriptionMaxLength)
        {
            throw new ArgumentException(
                $"配置说明长度不能超过 {ConfigDescriptionMaxLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 判断配置键或配置值是否疑似秘密凭据。
    /// </summary>
    public static bool LooksLikeSecret(
        string? configKey,
        string? configValue)
    {
        if (!string.IsNullOrWhiteSpace(configKey))
        {
            var upperKey = configKey.ToUpperInvariant();

            foreach (var fragment in ForbiddenKeyFragments)
            {
                if (upperKey.Contains(fragment, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(configValue))
        {
            foreach (var pattern in SecretValuePatterns)
            {
                if (pattern.IsMatch(configValue))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// 秘密凭据拦截；命中时抛出业务异常。
    /// </summary>
    public static void EnsureNotSecret(
        string? configKey,
        string? configValue)
    {
        if (LooksLikeSecret(configKey, configValue))
        {
            throw new InvalidOperationException(SecretNotAllowedMessage);
        }
    }

    /// <summary>
    /// 校验配置内容格式，并执行秘密拦截。
    /// 返回规范化后的取值与说明。
    /// </summary>
    public static (string ConfigKey, string ConfigGroup, string? ConfigValue, string? ConfigDescription)
        Validate(
            string? configKey,
            string? configValue,
            string? configGroup,
            string? configDescription)
    {
        var key = NormalizeConfigKey(configKey);
        var group = NormalizeConfigGroup(configGroup);
        var value = NormalizeConfigValue(configValue);
        var description = NormalizeConfigDescription(configDescription);

        EnsureNotSecret(key, value);

        return (key, group, value, description);
    }
}
