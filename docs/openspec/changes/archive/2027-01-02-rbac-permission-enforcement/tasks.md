# 后台 RBAC 权限判定、管理接口与审核接口收口 任务清单

## 1. 领域层

- [x] 1.1 新建 `Constants/PlatformPermissionCodes.cs`：8 个模块级权限码常量与 `All` 清单（车辆、司机、货源、成交、文件、系统配置、审计、角色权限）。
- [x] 1.2 `Constants/PlatformRoleCodes.cs` 增加 `All` 清单（`PLATFORM_ADMIN`、`PLATFORM_AUDITOR`）。
- [x] 1.3 新建 `Rules/RbacRules.cs`：角色/权限编码、名称、说明、模块编码规范化与校验；默认权限、默认角色、默认映射定义；`GetDefaultPermissionCodes`。
- [x] 1.4 `Constants/AuditLogCodes.cs`：新增 `RBAC`/`DRIVER`/`VEHICLE`/`FREIGHT` 模块，角色与权限管理动作、`DRIVER_STATUS_CHANGE`、`RBAC_QUERY`、`ACCESS_DENIED`，以及 `ROLE`/`PERMISSION`/`USER`/`DRIVER`/`VEHICLE`/`FREIGHT` 资源类型。

## 2. 应用层

- [x] 2.1 新建 `Rbac/Models/RbacModels.cs`：角色、权限、角色权限关联、用户角色关联的请求与视图模型。
- [x] 2.2 新建 `Rbac/IRbacService.cs`：角色/权限查询与维护、角色权限与用户角色分配/撤销，共 13 个方法。
- [x] 2.3 `IVehicleAuditService`、`IDriverAuditService`、`IFreightAuditService` 的待审核查询首参明确为审核人用户 ID，用于权限码判定。
- [x] 2.4 `IDriverManagementService` 新增 `ChangeStatusByPlatformAsync`（仅禁用与恢复正常）。

## 3. 基础设施层

- [x] 3.1 `PlatformRoleAuthorization` 新增 `HasPermissionAsync`（`UserRoles` → `Roles` → `RolePermissions` → `Permissions` 四表 join）；删除 `HasAnyRoleAsync` 与 `IsPlatformBackendAsync`；保留 `EnsureActiveOperatorAsync` 与 `IsPlatformAdminAsync`。
- [x] 3.2 新建 `Services/Rbac/RbacService.cs`：全部方法前置 `RBAC_MANAGE` 校验与失败审计；创建查重与唯一约束兜底转换；角色修改与启停 `RowVersion` 并发；分配/撤销与成功审计同事务提交。
- [x] 3.3 新建 `Services/Rbac/RbacSeeder.cs`：默认角色/权限幂等补齐；默认映射仅在角色首次创建时写入；`BootstrapAdminUserIds` 解析与首个管理员授予（系统审计）；重复执行不重复写入。
- [x] 3.4 审核与处置服务改权限码判定并写 `ACCESS_DENIED` 失败审计：`VehicleAuditService`、`DriverAuditService`、`DriverCertificateService`、`FreightAuditService`、`FreightDealService`（构造函数补 `AuditLogWriter`）。
- [x] 3.5 `DriverManagementService` 新增 `ChangeStatusByPlatformAsync`：目标状态限定禁用/恢复正常、`DRIVER_AUDIT` 权限判定、`RowVersion` 并发、`DRIVER_STATUS_CHANGE` 成功审计；用户侧 `ChangeStatusAsync` 继续拒绝该两类状态。
- [x] 3.6 `FileService`、`SystemConfigurationService`、`AuditLogService` 升级为权限码判定：文件访问改 `FILE_MANAGE`、文件删除改「`PLATFORM_ADMIN` 角色 + `FILE_MANAGE`」双重条件、系统配置查询与写入均要求 `SYSTEM_CONFIG_MANAGE`、审计查询要求 `AUDIT_LOG_VIEW`。

## 4. Web API 层

- [x] 4.1 新建 `Controllers/RbacController.cs`（`api/rbac`，14 个端点）。
- [x] 4.2 `DriverController` 新增 `PUT api/drivers/{driverId}/platform-status`（query 参数 `targetStatus`、`rowVersion`）。
- [x] 4.3 `Program.cs` 注册 `IRbacService`；启动后执行 `RbacSeeder.SeedAsync` 并读取 `Rbac:BootstrapAdminUserIds`，异常仅记录错误日志、不阻断启动。

## 5. 测试

- [x] 5.1 单元测试：`UnitTests/Rbac/RbacRulesTests.cs`（6 项）。
- [x] 5.2 集成测试：`IntegrationTests/Rbac/RbacSeedingTests.cs`（4 项）。
- [x] 5.3 集成测试：`IntegrationTests/Rbac/RbacServiceTests.cs`（8 项）。
- [x] 5.4 集成测试：`IntegrationTests/Rbac/RbacPermissionEnforcementTests.cs`（7 项）。
- [x] 5.5 新建 `IntegrationTests/Rbac/RbacTestHelper.cs`；`FileTestHelper.AssignRoleAsync` 与 `DealTestHelper.CreateAdministratorAsync` 统一走 RBAC 种子与角色分配。
- [x] 5.6 既有测试调整：`VehicleAuditServiceTests`、`DriverAuditServiceTests`、`DriverCertificateServiceTests`、`DriverManagementServiceTests`、`FreightAuditServiceTests` 注入 `AuditLogWriter` 并使用默认审核员；`SystemConfigurationServiceTests` 查询用例改为断言审核员被拒绝。

## 6. 验证

- [x] 6.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 6.2 单元测试全部通过：**130/130 通过，0 失败 0 跳过**（须带 `--settings src/CityRelay.IntegrationTests/.runsettings`；含新增 `RbacRulesTests` 6 项）。
- [x] 6.3 集成测试全部通过：**287/287 通过，0 失败 0 跳过**（含新增 RBAC 20 项：`RbacSeedingTests` 4、`RbacServiceTests` 9、`RbacPermissionEnforcementTests` 7）。
- [x] 6.4 `openspec validate --all --strict` 通过（**17/17**：8 个基线 spec + 9 个变更）。
- [x] 6.5 `dotnet ef migrations has-pending-model-changes` 无待变更（无结构变化：`No changes have been made to the model since the last migration.`）。

## 7. 文档同步

- [x] 7.1 `README.md`：变更清单、能力清单、验证记录、待办清单。
- [x] 7.2 `docs/AI_HANDOFF_PROMPT.md`：工作顺序、已确认语义、测试基线。
- [x] 7.3 `docs/openspec/docs/08-已知限制与待验证事项.md`：RBAC 权限判定由待办转已完成。
- [x] 7.4 `.workbuddy/memory/2026-12-31.md`：追加本阶段工作日志。

## 8. 遗留与待确认

- [ ] 8.1 前端工程与后台菜单/按钮级权限可见性控制未实现。
- [ ] 8.2 权限判定未引入缓存，每次判定查询数据库。
- [ ] 8.3 角色与权限不支持删除，仅支持启用/禁用。
- [ ] 8.4 报价相关资源权限（业务归属校验口径）仍为既有遗留项，不在本次范围。
