using System.Text.RegularExpressions;
using CityRelay.Domain.Enums;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 审计日志业务规则（DB13）。
/// 覆盖操作主体约束与审计摘要脱敏。
/// </summary>
public static class AuditLogRules
{
    /// <summary>
    /// TraceId 最大长度。
    /// </summary>
    public const int TraceIdMaxLength = 64;

    /// <summary>
    /// ModuleCode 最大长度。
    /// </summary>
    public const int ModuleCodeMaxLength = 50;

    /// <summary>
    /// ActionCode 最大长度。
    /// </summary>
    public const int ActionCodeMaxLength = 100;

    /// <summary>
    /// ResourceType 最大长度。
    /// </summary>
    public const int ResourceTypeMaxLength = 50;

    /// <summary>
    /// ResourceId 最大长度。
    /// </summary>
    public const int ResourceIdMaxLength = 64;

    /// <summary>
    /// ClientIp 最大长度。
    /// </summary>
    public const int ClientIpMaxLength = 45;

    /// <summary>
    /// UserAgent 最大长度。
    /// </summary>
    public const int UserAgentMaxLength = 512;

    /// <summary>
    /// ActionSummary 最大长度。
    /// </summary>
    public const int ActionSummaryMaxLength = 1000;

    private static readonly Regex[] SummarySanitizers =
    [
        // password=... / token=... / authorization: ... 等敏感赋值
        new(
            @"(?i)\b(password|passwd|pwd|secret|token|authorization|connectionstring|api[_-]?key|access[_-]?key|private[_-]?key)\s*[=:]\s*[^\s;,，；]+",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // Bearer 令牌
        new(
            @"(?i)\bbearer\s+[A-Za-z0-9\-._~+/]+=*",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // JWT 三段式结构
        new(
            @"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // 数据库连接字符串片段
        new(
            @"(?i)\b(server|data\s+source|initial\s+catalog|user\s+id|uid)\s*=\s*[^;\s]+",
            RegexOptions.Compiled | RegexOptions.CultureInvariant),
        // PEM 私钥标记
        new(
            @"(?i)-----BEGIN[^-]*PRIVATE KEY-----",
            RegexOptions.Compiled | RegexOptions.CultureInvariant)
    ];

    /// <summary>
    /// 校验操作主体与操作人类型的匹配关系：
    /// 用户/管理员操作必须提供操作主体用户；系统操作不得绑定操作主体用户。
    /// </summary>
    public static void ValidateActor(
        AuditOperatorType actorType,
        long? actorUserId)
    {
        if (!Enum.IsDefined(actorType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(actorType),
                "操作人类型取值非法。");
        }

        if (actorType == AuditOperatorType.System)
        {
            if (actorUserId.HasValue)
            {
                throw new ArgumentException(
                    "系统操作不得指定操作主体用户。",
                    nameof(actorUserId));
            }

            return;
        }

        if (actorUserId is null || actorUserId <= 0)
        {
            throw new ArgumentException(
                "用户或平台后台管理员操作必须提供操作主体用户。",
                nameof(actorUserId));
        }
    }

    /// <summary>
    /// 校验必填编码字段。
    /// </summary>
    public static string ValidateCode(
        string? value,
        int maxLength,
        string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{paramName} 不能为空。", paramName);
        }

        var normalized = value.Trim();

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(
                $"{paramName} 长度不能超过 {maxLength} 个字符。",
                paramName);
        }

        return normalized;
    }

    /// <summary>
    /// 规范化链路标识；缺失时生成新的 32 位十六进制标识。
    /// </summary>
    public static string NormalizeTraceId(string? traceId)
    {
        if (string.IsNullOrWhiteSpace(traceId))
        {
            return Guid.NewGuid().ToString("N");
        }

        var normalized = traceId.Trim();

        return normalized.Length <= TraceIdMaxLength
            ? normalized
            : normalized[..TraceIdMaxLength];
    }

    /// <summary>
    /// 规范化可选短文本；空白返回 null，超长截断。
    /// </summary>
    public static string? NormalizeOptionalText(
        string? value,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();

        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength];
    }

    /// <summary>
    /// 脱敏并截断审计摘要；禁止出现密码、令牌、连接串等敏感明文。
    /// </summary>
    public static string? SanitizeSummary(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return null;
        }

        var normalized = summary
            .Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Trim();

        foreach (var pattern in SummarySanitizers)
        {
            normalized = pattern.Replace(normalized, match =>
            {
                if (match.Value.Contains('=') && match.Groups.Count > 1)
                {
                    return $"{match.Groups[1].Value}=***";
                }

                if (match.Value.Contains(':') && match.Groups.Count > 1)
                {
                    return $"{match.Groups[1].Value}: ***";
                }

                if (match.Value.StartsWith("Bearer", StringComparison.OrdinalIgnoreCase))
                {
                    return "Bearer ***";
                }

                return "***";
            });
        }

        normalized = normalized.Trim();

        if (normalized.Length == 0)
        {
            return null;
        }

        return normalized.Length <= ActionSummaryMaxLength
            ? normalized
            : normalized[..ActionSummaryMaxLength];
    }
}
