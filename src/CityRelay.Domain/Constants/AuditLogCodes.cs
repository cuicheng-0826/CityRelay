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
    }
}
