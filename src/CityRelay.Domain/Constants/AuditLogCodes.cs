namespace CityRelay.Domain.Constants;

/// <summary>
/// 审计日志使用的模块、动作与资源类型编码。
/// 对应 AuditLogs.ModuleCode、ActionCode、ResourceType。
/// 编码统一大写，不含敏感信息，便于按 (ModuleCode, ActionCode, CreatedAt) 检索。
/// </summary>
public static class AuditLogCodes
{
    /// <summary>
    /// 模块编码。
    /// </summary>
    public static class Modules
    {
        /// <summary>
        /// 文件管理。
        /// </summary>
        public const string File = "FILE";

        /// <summary>
        /// 系统配置管理。
        /// </summary>
        public const string SystemConfig = "SYSTEM_CONFIG";

        /// <summary>
        /// 审计日志管理。
        /// </summary>
        public const string AuditLog = "AUDIT_LOG";

        /// <summary>
        /// 撮合成交。
        /// </summary>
        public const string Deal = "DEAL";

        /// <summary>
        /// 后台角色与权限管理。
        /// </summary>
        public const string Rbac = "RBAC";

        /// <summary>
        /// 司机管理。
        /// </summary>
        public const string Driver = "DRIVER";

        /// <summary>
        /// 车辆管理。
        /// </summary>
        public const string Vehicle = "VEHICLE";

        /// <summary>
        /// 货源管理。
        /// </summary>
        public const string Freight = "FREIGHT";
    }

    /// <summary>
    /// 动作编码。
    /// </summary>
    public static class Actions
    {
        /// <summary>
        /// 上传文件。
        /// </summary>
        public const string FileUpload = "FILE_UPLOAD";

        /// <summary>
        /// 下载或访问文件内容。
        /// </summary>
        public const string FileDownload = "FILE_DOWNLOAD";

        /// <summary>
        /// 查询文件内容失败（无权限、已删除或存储异常）。
        /// </summary>
        public const string FileAccess = "FILE_ACCESS";

        /// <summary>
        /// 删除文件。
        /// </summary>
        public const string FileDelete = "FILE_DELETE";

        /// <summary>
        /// 创建系统配置。
        /// </summary>
        public const string ConfigCreate = "CONFIG_CREATE";

        /// <summary>
        /// 修改系统配置。
        /// </summary>
        public const string ConfigUpdate = "CONFIG_UPDATE";

        /// <summary>
        /// 查询审计日志。
        /// </summary>
        public const string AuditLogQuery = "AUDIT_LOG_QUERY";

        /// <summary>
        /// 接受报价并创建成交。
        /// </summary>
        public const string DealCreate = "DEAL_CREATE";

        /// <summary>
        /// 申请解除成交。
        /// </summary>
        public const string DealCloseRequest = "DEAL_CLOSE_REQUEST";

        /// <summary>
        /// 确认解除成交。
        /// </summary>
        public const string DealCloseConfirm = "DEAL_CLOSE_CONFIRM";

        /// <summary>
        /// 拒绝解除成交。
        /// </summary>
        public const string DealCloseReject = "DEAL_CLOSE_REJECT";

        /// <summary>
        /// 平台后台取消成交。
        /// </summary>
        public const string DealAdminCancel = "DEAL_ADMIN_CANCEL";

        /// <summary>
        /// 创建后台角色。
        /// </summary>
        public const string RoleCreate = "ROLE_CREATE";

        /// <summary>
        /// 修改后台角色。
        /// </summary>
        public const string RoleUpdate = "ROLE_UPDATE";

        /// <summary>
        /// 启用后台角色。
        /// </summary>
        public const string RoleEnable = "ROLE_ENABLE";

        /// <summary>
        /// 禁用后台角色。
        /// </summary>
        public const string RoleDisable = "ROLE_DISABLE";

        /// <summary>
        /// 创建权限。
        /// </summary>
        public const string PermissionCreate = "PERMISSION_CREATE";

        /// <summary>
        /// 修改权限。
        /// </summary>
        public const string PermissionUpdate = "PERMISSION_UPDATE";

        /// <summary>
        /// 启用权限。
        /// </summary>
        public const string PermissionEnable = "PERMISSION_ENABLE";

        /// <summary>
        /// 禁用权限。
        /// </summary>
        public const string PermissionDisable = "PERMISSION_DISABLE";

        /// <summary>
        /// 为角色分配权限。
        /// </summary>
        public const string RolePermissionAssign = "ROLE_PERMISSION_ASSIGN";

        /// <summary>
        /// 撤销角色权限。
        /// </summary>
        public const string RolePermissionRevoke = "ROLE_PERMISSION_REVOKE";

        /// <summary>
        /// 为用户分配后台角色。
        /// </summary>
        public const string UserRoleAssign = "USER_ROLE_ASSIGN";

        /// <summary>
        /// 撤销用户后台角色。
        /// </summary>
        public const string UserRoleRevoke = "USER_ROLE_REVOKE";

        /// <summary>
        /// 后台变更用户账户状态（禁用、恢复正常或代用户注销）。
        /// </summary>
        public const string UserStatusChange = "USER_STATUS_CHANGE";

        /// <summary>
        /// 平台侧变更司机业务状态。
        /// </summary>
        public const string DriverStatusChange = "DRIVER_STATUS_CHANGE";

        /// <summary>
        /// 平台后台变更货源业务状态（上架、恢复上架或下架）。
        /// </summary>
        public const string FreightStatusChange = "FREIGHT_STATUS_CHANGE";

        /// <summary>
        /// 人工审核未启用时一键自动通过存量待审核司机档案。
        /// </summary>
        public const string DriverAuditAutoApprove = "DRIVER_AUDIT_AUTO_APPROVE";

        /// <summary>
        /// 人工审核未启用时一键自动通过存量待审核司机证件。
        /// </summary>
        public const string DriverCertificateAuditAutoApprove = "DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE";

        /// <summary>
        /// 人工审核未启用时一键自动通过存量待审核车辆。
        /// </summary>
        public const string VehicleAuditAutoApprove = "VEHICLE_AUDIT_AUTO_APPROVE";

        /// <summary>
        /// 人工审核未启用时一键自动通过存量待审核车辆证件。
        /// </summary>
        public const string VehicleCertificateAuditAutoApprove = "VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE";

        /// <summary>
        /// 人工审核未启用时一键自动确认存量待审核成交解除申请。
        /// </summary>
        public const string DealCloseAutoConfirm = "DEAL_CLOSE_AUTO_CONFIRM";

        /// <summary>
        /// 查询后台角色与权限数据（用于记录被拒绝的查询）。
        /// </summary>
        public const string RbacQuery = "RBAC_QUERY";

        /// <summary>
        /// 后台操作因缺少角色权限被拒绝。
        /// </summary>
        public const string AccessDenied = "ACCESS_DENIED";
    }

    /// <summary>
    /// 资源类型编码。
    /// </summary>
    public static class ResourceTypes
    {
        /// <summary>
        /// 文件记录。
        /// </summary>
        public const string File = "FILE";

        /// <summary>
        /// 系统配置。
        /// </summary>
        public const string SystemConfig = "SYSTEM_CONFIG";

        /// <summary>
        /// 审计日志（用于记录被拒绝的审计查询）。
        /// </summary>
        public const string AuditLog = "AUDIT_LOG";

        /// <summary>
        /// 成交记录。
        /// </summary>
        public const string Deal = "FREIGHT_DEAL";

        /// <summary>
        /// 后台角色。
        /// </summary>
        public const string Role = "ROLE";

        /// <summary>
        /// 权限。
        /// </summary>
        public const string Permission = "PERMISSION";

        /// <summary>
        /// 用户。
        /// </summary>
        public const string User = "USER";

        /// <summary>
        /// 司机档案。
        /// </summary>
        public const string Driver = "DRIVER";

        /// <summary>
        /// 车辆。
        /// </summary>
        public const string Vehicle = "VEHICLE";

        /// <summary>
        /// 货源。
        /// </summary>
        public const string Freight = "FREIGHT";
    }
}
