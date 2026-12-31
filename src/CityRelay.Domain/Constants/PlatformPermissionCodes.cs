namespace CityRelay.Domain.Constants;

/// <summary>
/// 平台后台权限编码（对应 Permissions.PermissionCode）。
///
/// 后台操作必须同时满足：账户状态正常、持有已启用的后台角色、
/// 角色拥有已启用且编码匹配的权限、目标资源符合业务访问条件。
/// 每个后台能力模块对应一个权限码；货主与司机的业务身份不属于后台角色体系。
/// </summary>
public static class PlatformPermissionCodes
{
    /// <summary>
    /// 车辆资料审核（含待审核列表）。
    /// </summary>
    public const string VehicleAudit = "VEHICLE_AUDIT";

    /// <summary>
    /// 司机资料审核、司机证件审核与司机状态平台侧处置（禁用/恢复正常）。
    /// </summary>
    public const string DriverAudit = "DRIVER_AUDIT";

    /// <summary>
    /// 货源资料审核（含待审核列表）。
    /// </summary>
    public const string FreightAudit = "FREIGHT_AUDIT";

    /// <summary>
    /// 成交解除审核（确认解除/拒绝解除）与管理员取消。
    /// </summary>
    public const string DealManage = "DEAL_MANAGE";

    /// <summary>
    /// 文件管理（后台访问他人文件、删除他人文件）。
    /// </summary>
    public const string FileManage = "FILE_MANAGE";

    /// <summary>
    /// 系统配置管理（创建、修改、查询）。
    /// </summary>
    public const string SystemConfigManage = "SYSTEM_CONFIG_MANAGE";

    /// <summary>
    /// 审计日志查询。
    /// </summary>
    public const string AuditLogView = "AUDIT_LOG_VIEW";

    /// <summary>
    /// 后台角色与权限管理（角色、权限、用户角色分配、角色权限分配）。
    /// </summary>
    public const string RbacManage = "RBAC_MANAGE";

    /// <summary>
    /// 全部权限编码。
    /// </summary>
    public static readonly IReadOnlyList<string> All =
    [
        VehicleAudit,
        DriverAudit,
        FreightAudit,
        DealManage,
        FileManage,
        SystemConfigManage,
        AuditLogView,
        RbacManage
    ];
}
