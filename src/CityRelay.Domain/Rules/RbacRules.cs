using System.Text.RegularExpressions;
using CityRelay.Domain.Constants;

namespace CityRelay.Domain.Rules;

/// <summary>
/// 后台角色与权限业务规则（RBAC）。
/// 覆盖角色/权限编码格式校验，以及默认角色、默认权限与默认映射的定义。
/// </summary>
public static class RbacRules
{
    /// <summary>
    /// 角色编码最大长度（对应 Roles.RoleCode）。
    /// </summary>
    public const int RoleCodeMaxLength = 50;

    /// <summary>
    /// 角色名称最大长度。
    /// </summary>
    public const int RoleNameMaxLength = 100;

    /// <summary>
    /// 角色说明最大长度。
    /// </summary>
    public const int RoleDescriptionMaxLength = 500;

    /// <summary>
    /// 权限编码最大长度（对应 Permissions.PermissionCode）。
    /// </summary>
    public const int PermissionCodeMaxLength = 100;

    /// <summary>
    /// 权限名称最大长度。
    /// </summary>
    public const int PermissionNameMaxLength = 100;

    /// <summary>
    /// 权限所属模块编码最大长度。
    /// </summary>
    public const int ModuleCodeMaxLength = 50;

    /// <summary>
    /// 权限说明最大长度。
    /// </summary>
    public const int PermissionDescriptionMaxLength = 500;

    private static readonly Regex CodePattern =
        new("^[A-Z][A-Z0-9_]*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// 默认权限定义。
    /// </summary>
    public sealed record PermissionDefinition(
        string Code,
        string Name,
        string ModuleCode,
        string Description);

    /// <summary>
    /// 默认角色定义。
    /// </summary>
    public sealed record RoleDefinition(
        string Code,
        string Name,
        string Description,
        IReadOnlyList<string> PermissionCodes);

    /// <summary>
    /// 系统默认权限清单（启动种子与测试共用）。
    /// </summary>
    public static readonly IReadOnlyList<PermissionDefinition> DefaultPermissions =
    [
        new(
            PlatformPermissionCodes.VehicleAudit,
            "车辆资料与车辆证件审核",
            "VEHICLE",
            "审核车辆资料与车辆证件（通过/拒绝），查询待审核车辆与待审核车辆证件。"),
        new(
            PlatformPermissionCodes.DriverAudit,
            "司机资料审核与状态处置",
            "DRIVER",
            "审核司机资料与司机证件（通过/拒绝），查询司机证件审核列表，执行司机禁用与恢复正常。"),
        new(
            PlatformPermissionCodes.FreightAudit,
            "货源资料审核",
            "FREIGHT",
            "审核货源资料（通过/拒绝）并查询待审核货源。"),
        new(
            PlatformPermissionCodes.DealManage,
            "成交处置",
            "DEAL",
            "确认解除成交、拒绝解除与管理员取消成交。"),
        new(
            PlatformPermissionCodes.FileManage,
            "文件管理",
            "FILE",
            "后台访问文件元数据与内容，删除非本人上传的文件。"),
        new(
            PlatformPermissionCodes.SystemConfigManage,
            "系统配置管理",
            "SYSTEM_CONFIG",
            "创建、修改与查询系统配置。"),
        new(
            PlatformPermissionCodes.AuditLogView,
            "审计日志查询",
            "AUDIT_LOG",
            "查询审计日志。"),
        new(
            PlatformPermissionCodes.RbacManage,
            "角色权限管理",
            "RBAC",
            "管理后台角色、权限及其分配关系。")
    ];

    /// <summary>
    /// 系统默认角色清单。
    /// 平台管理员拥有全部权限；平台审核员拥有三类审核、成交处置、
    /// 审计日志查询与文件管理，不含系统配置管理与角色权限管理。
    /// </summary>
    public static readonly IReadOnlyList<RoleDefinition> DefaultRoles =
    [
        new(
            PlatformRoleCodes.PlatformAdmin,
            "平台管理员",
            "拥有平台全部后台管理权限。",
            PlatformPermissionCodes.All),
        new(
            PlatformRoleCodes.PlatformAuditor,
            "平台审核员",
            "负责车辆、司机、货源资料审核与成交处置，可查询审计日志并访问文件。",
            [
                PlatformPermissionCodes.VehicleAudit,
                PlatformPermissionCodes.DriverAudit,
                PlatformPermissionCodes.FreightAudit,
                PlatformPermissionCodes.DealManage,
                PlatformPermissionCodes.AuditLogView,
                PlatformPermissionCodes.FileManage
            ])
    ];

    /// <summary>
    /// 取指定角色编码的默认权限编码清单；非内置角色返回空清单。
    /// </summary>
    public static IReadOnlyList<string> GetDefaultPermissionCodes(string roleCode)
    {
        foreach (var role in DefaultRoles)
        {
            if (string.Equals(role.Code, roleCode, StringComparison.Ordinal))
            {
                return role.PermissionCodes;
            }
        }

        return [];
    }

    /// <summary>
    /// 规范化并校验角色编码（大写字母、数字、下划线，且以大写字母开头）。
    /// </summary>
    public static string NormalizeRoleCode(string? roleCode)
    {
        return NormalizeCode(roleCode, RoleCodeMaxLength, "角色编码");
    }

    /// <summary>
    /// 规范化并校验角色名称。
    /// </summary>
    public static string NormalizeRoleName(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            throw new ArgumentException("角色名称不能为空。");
        }

        var normalized = roleName.Trim();

        if (normalized.Length > RoleNameMaxLength)
        {
            throw new ArgumentException(
                $"角色名称长度不能超过 {RoleNameMaxLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 规范化角色说明；空白说明按无值处理。
    /// </summary>
    public static string? NormalizeRoleDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();

        if (normalized.Length > RoleDescriptionMaxLength)
        {
            throw new ArgumentException(
                $"角色说明长度不能超过 {RoleDescriptionMaxLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 规范化并校验权限编码（大写字母、数字、下划线，且以大写字母开头）。
    /// </summary>
    public static string NormalizePermissionCode(string? permissionCode)
    {
        return NormalizeCode(permissionCode, PermissionCodeMaxLength, "权限编码");
    }

    /// <summary>
    /// 规范化并校验权限名称。
    /// </summary>
    public static string NormalizePermissionName(string? permissionName)
    {
        if (string.IsNullOrWhiteSpace(permissionName))
        {
            throw new ArgumentException("权限名称不能为空。");
        }

        var normalized = permissionName.Trim();

        if (normalized.Length > PermissionNameMaxLength)
        {
            throw new ArgumentException(
                $"权限名称长度不能超过 {PermissionNameMaxLength} 个字符。");
        }

        return normalized;
    }

    /// <summary>
    /// 规范化并校验权限所属模块编码。
    /// </summary>
    public static string NormalizeModuleCode(string? moduleCode)
    {
        return NormalizeCode(moduleCode, ModuleCodeMaxLength, "所属模块编码");
    }

    /// <summary>
    /// 规范化权限说明；空白说明按无值处理。
    /// </summary>
    public static string? NormalizePermissionDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var normalized = description.Trim();

        if (normalized.Length > PermissionDescriptionMaxLength)
        {
            throw new ArgumentException(
                $"权限说明长度不能超过 {PermissionDescriptionMaxLength} 个字符。");
        }

        return normalized;
    }

    private static string NormalizeCode(
        string? value,
        int maxLength,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{fieldName}不能为空。");
        }

        var normalized = value.Trim();

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(
                $"{fieldName}长度不能超过 {maxLength} 个字符。");
        }

        if (!CodePattern.IsMatch(normalized))
        {
            throw new ArgumentException(
                $"{fieldName}只能包含大写字母、数字和下划线，且必须以大写字母开头。");
        }

        return normalized;
    }
}
