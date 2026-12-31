# 文件管理、系统配置与审计（DB13）任务清单

## 1. 领域层

- [x] 1.1 `FileStatus.Archived` 更名为 `FileStatus.StorageError`（取值 3 不变），注释改为「存储异常」。
- [x] 1.2 `FileCategory` 明确 1—5 为开放分类、6—9 为保留未开放，上传必须拒绝。
- [x] 1.3 新建 `Rules/FileRules.cs`：分类开放判定、魔数识别、MIME/扩展名/大小校验、原始文件名规范化、存储文件名与路径生成。
- [x] 1.4 新建 `Rules/SystemConfigurationRules.cs`：配置键/分组/值/说明格式校验与秘密凭据识别。
- [x] 1.5 新建 `Rules/AuditLogRules.cs`：操作主体约束、链路标识规范化、摘要脱敏与截断。
- [x] 1.6 新建 `Constants/AuditLogCodes.cs`：审计模块、动作与资源类型编码。

## 2. 应用层

- [x] 2.1 新建 `Common/IRequestContext.cs`：TraceId、ClientIp、UserAgent 抽象。
- [x] 2.2 新建 `Files/IFileService.cs`、`Files/IFileStorage.cs`、`Files/Models/FileModels.cs`。
- [x] 2.3 新建 `Configs/ISystemConfigurationService.cs`、`Configs/Models/SystemConfigurationModels.cs`。
- [x] 2.4 新建 `Audits/IAuditLogService.cs`、`Audits/Models/AuditLogModels.cs`。

## 3. 基础设施层

- [x] 3.1 新建 `Storage/FileStorageOptions.cs`、`Services/Files/LocalFileStorage.cs`：本地存储、路径规范化与越界校验。
- [x] 3.2 新建 `Security/PlatformRoleAuthorization.cs`：操作人账户校验与基于 `PlatformRoleCodes` 的后台角色判定。
- [x] 3.3 新建 `Services/Audits/AuditLogEntry.cs`、`AuditLogWriter.cs`、`AuditLogService.cs`：同事务/独立写入、脱敏、查询与失败查询审计。
- [x] 3.4 `CityRelayDbContext` 重写保存方法，拒绝修改或删除审计日志。
- [x] 3.5 新建 `Services/Files/FileService.cs`：上传校验与落盘、元数据/列表查询、访问授权、下载、逻辑删除、引用检查与失败审计。
- [x] 3.6 新建 `Services/Configs/SystemConfigurationService.cs`：创建、修改（RowVersion）、查询、秘密拦截、权限与审计。
- [x] 3.7 报价接受与成交四类写操作写入审计日志；构造注入 `AuditLogWriter`。
- [x] 3.8 接入 `DomainValidationLimits`：报价初始议价轮次、车型编码范围校验。

## 4. Web API 层

- [x] 4.1 新建 `Controllers/FileController.cs`（`api/files`，5 个端点）。
- [x] 4.2 新建 `Controllers/SystemConfigController.cs`（`api/system-configs`，4 个端点）。
- [x] 4.3 新建 `Controllers/AuditLogController.cs`（`api/audit-logs`，1 个端点）。
- [x] 4.4 新建 `Infrastructure/HttpRequestContext.cs`；控制器基类补充 403 映射；`Program.cs` 注册存储与三个服务、`AuditLogWriter`、`IRequestContext`。

## 5. 测试

- [x] 5.1 单元测试：`UnitTests/Files/FileRulesTests.cs`（8 项）。
- [x] 5.2 单元测试：`UnitTests/Infrastructure/SystemConfigurationRulesTests.cs`（6 项）。
- [x] 5.3 单元测试：`UnitTests/Infrastructure/AuditLogRulesTests.cs`（5 项）。
- [x] 5.4 集成测试：`IntegrationTests/Files/FileServiceTests.cs`（15 项）。
- [x] 5.5 集成测试：`IntegrationTests/Files/SystemConfigurationServiceTests.cs`（8 项）。
- [x] 5.6 集成测试：`IntegrationTests/Files/AuditLogServiceTests.cs`（4 项）。
- [x] 5.7 集成测试：`IntegrationTests/Deals/DealAuditTests.cs`（4 项）。
- [x] 5.8 同步更新既有测试工厂，注入 `AuditLogWriter` 与测试请求上下文。

## 6. 验证

- [x] 6.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 6.2 单元测试全部通过（124/124，含新增 19 项；须带 `--settings src/CityRelay.IntegrationTests/.runsettings`）。
- [x] 6.3 集成测试全部通过（267/267，含新增 31 项）。
- [x] 6.4 `openspec validate --all --strict` 通过（16/16）。
- [x] 6.5 `dotnet ef migrations has-pending-model-changes` 无待变更（无结构变化）。

## 7. 文档同步

- [x] 7.1 `README.md`：能力清单、变更清单、验证记录、待办清单。
- [x] 7.2 `docs/openspec/docs/08-已知限制与待验证事项.md`：文件语义待确认项转为已裁定，补充 DB13 已完成项。
- [x] 7.3 `docs/AI_HANDOFF_PROMPT.md`：工作顺序、已确认语义、枚举/测试基线更新。
- [x] 7.4 `docs/database/tables/DB13_系统基础设施/23_FileRecords.md`：分类与状态语义对齐。
- [x] 7.5 `.workbuddy/memory/2026-12-31.md`：追加本阶段工作日志。

## 8. 遗留与待确认

- [ ] 8.1 完整后台 RBAC 权限判定未落地，当前按已启用角色编码放行，不校验权限码。
- [ ] 8.2 对象存储提供方仅保留抽象与枚举值，未实现具体存储适配。
- [ ] 8.3 短期签名访问地址未实现，当前以已认证接口 + 每次权限校验返回内容。
- [ ] 8.4 物理文件与数据库之间无分布式事务：数据库保存失败尽力清理物理文件，极端情况下可能残留孤立物理文件，需后续清理任务。
- [ ] 8.5 文件与系统配置的前端界面未实现。
