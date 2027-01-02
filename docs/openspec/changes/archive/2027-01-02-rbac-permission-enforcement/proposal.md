# 变更提案：后台 RBAC 权限判定、管理接口与审核接口收口

## 1. 变更背景

DB13 已落地 `PlatformRoleAuthorization`（按「账户正常 + 持有已启用 `PLATFORM_ADMIN`/`PLATFORM_AUDITOR` 角色编码」放行）与文件、系统配置、审计服务，但存在以下缺口：

- `Permissions`、`RolePermissions` 两张表没有任何读写与判定逻辑，权限码判定链缺失；所有启用后台角色实际拥有相同能力。
- 后台角色与权限没有任何管理接口，无法创建角色、分配权限或给用户授予后台角色。
- 三类审核（车辆、司机与司机证件、货源）与成交处置接口只校验角色是否存在并启用，未按权限码判定。
- 文件访问按角色编码放行、系统配置查询允许审核员读取，授权口径偏宽；文件删除仅依赖角色编码。
- 司机档案的禁用与恢复正常仅存在于服务内部语义（用户侧自助入口拒绝该操作），平台侧无开放入口。
- 数据库没有任何默认角色、权限与映射数据，部署后无法产生首个后台管理员。

## 2. 变更目标

1. 建立权限码判定链：`Users(UserStatus = Normal)` → `UserRoles` → `Roles(IsEnabled = Enabled)` → `RolePermissions` → `Permissions(IsEnabled = true 且 PermissionCode 匹配)`；资源归属仍由业务服务校验。
2. 定义 8 个模块级权限码与两个内置角色的默认权限映射。
3. 提供启动幂等种子（角色/权限/默认映射），支持 `Rbac:BootstrapAdminUserIds` 指定首个管理员。
4. 提供角色与权限管理接口全量（角色查询/创建/修改/启停、权限查询/创建/修改/启停、角色权限查询/分配/撤销、用户角色查询/分配/撤销），全部要求 `RBAC_MANAGE` 且写审计。
5. 三类审核、司机证件审核与成交处置改为权限码判定；文件、系统配置、审计日志接口升级为权限码判定；拒绝时写入 `ACCESS_DENIED` 失败审计。
6. 新增平台侧司机状态变更入口（仅禁用与恢复正常），要求 `DRIVER_AUDIT` 权限并写审计。

## 3. 范围

### 3.1 包含

- 领域层：`PlatformPermissionCodes`、`RbacRules`（编码/名称/说明规范化与默认定义）、`PlatformRoleCodes.All`、`AuditLogCodes` 扩展（`RBAC`/`DRIVER`/`VEHICLE`/`FREIGHT` 模块、角色权限管理与司机状态变更动作、相关资源类型）。
- 应用层：`IRbacService` 与模型、`IDriverManagementService.ChangeStatusByPlatformAsync`、三类审核待审核查询首参语义调整为审核人并用于权限判定。
- 基础设施层：`PlatformRoleAuthorization.HasPermissionAsync` 判定链；`RbacService`（13 个方法）；`RbacSeeder`（启动种子与 `ParseUserIds`）；车辆/司机/司机证件/货源审核服务、成交服务、文件服务、系统配置服务、审计服务改权限码判定；司机管理服务新增平台侧状态变更。
- Web API 层：`RbacController`（`api/rbac`，14 个端点）、`DriverController` 新增 `PUT api/drivers/{driverId}/platform-status`、`Program.cs` 注册 `IRbacService` 并在启动时执行种子（失败仅记录日志，不阻断启动）。
- 测试：`RbacRulesTests`（单元）、`RbacSeedingTests`、`RbacServiceTests`、`RbacPermissionEnforcementTests`（集成），以及受影响的既有测试工厂与断言调整。

### 3.2 不包含

- 前端工程、菜单与按钮级可见性控制。
- 权限缓存；当前每次判定查询数据库，不引入缓存失效问题。
- 超出 8 个模块级权限码的细粒度权限（字段级、单操作级拆分）。
- 角色与权限的删除能力；仅提供启用/禁用，避免破坏历史关联。
- 修改 R3.1 数据库结构、EF 模型快照或 Migration：本次无结构变化，种子数据仅新增行。

## 4. 已确认的业务语义（2026-12-31 项目负责人确认）

| 项 | 结论 |
| --- | --- |
| 权限码粒度 | 按模块单一权限码，共 8 个：`VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`SYSTEM_CONFIG_MANAGE`、`AUDIT_LOG_VIEW`、`RBAC_MANAGE` |
| 默认角色—权限映射 | `PLATFORM_ADMIN` 拥有全部 8 个；`PLATFORM_AUDITOR` 拥有三类审核 + `DEAL_MANAGE` + `AUDIT_LOG_VIEW` + `FILE_MANAGE`，不含 `SYSTEM_CONFIG_MANAGE` 与 `RBAC_MANAGE` |
| 初始化方式 | 应用启动幂等种子（角色/权限/默认映射）+ 可选配置项 `Rbac:BootstrapAdminUserIds`（环境变量 `Rbac__BootstrapAdminUserIds`）指定首个管理员 |
| 交付范围 | RBAC 管理接口全量 + 三类审核与成交处置改权限码判定 + 文件/配置/审计接口升级权限码判定 + 开放司机禁用与恢复正常的平台侧入口 |

### 4.1 权限码与默认映射

| 权限码 | 模块 | 模块编码 | `PLATFORM_ADMIN` | `PLATFORM_AUDITOR` |
| --- | --- | --- | --- | --- |
| `VEHICLE_AUDIT` | 车辆资料审核 | VEHICLE | 是 | 是 |
| `DRIVER_AUDIT` | 司机资料审核与状态处置 | DRIVER | 是 | 是 |
| `FREIGHT_AUDIT` | 货源资料审核 | FREIGHT | 是 | 是 |
| `DEAL_MANAGE` | 成交处置 | DEAL | 是 | 是 |
| `FILE_MANAGE` | 文件管理 | FILE | 是 | 是 |
| `SYSTEM_CONFIG_MANAGE` | 系统配置管理 | SYSTEM_CONFIG | 是 | 否 |
| `AUDIT_LOG_VIEW` | 审计日志查询 | AUDIT_LOG | 是 | 是 |
| `RBAC_MANAGE` | 角色权限管理 | RBAC | 是 | 否 |

## 5. 兼容性与行为变化

- **权限收紧（预期变化）**：
  1. 系统配置查询由「管理员或审核员」收紧为仅 `SYSTEM_CONFIG_MANAGE`（默认仅管理员），审核员不再可查询配置。
  2. 删除他人文件由「平台管理员或审核员」收紧为「启用 `PLATFORM_ADMIN` 角色 且 `FILE_MANAGE` 权限」双重条件。
- **接口语义**：审核类待审核列表接口首参由「审核员用户 ID（仅校验角色）」升级为「审核员用户 ID（执行权限码判定）」，HTTP 路径与请求结构不变。
- **构造注入**：`VehicleAuditService`、`DriverAuditService`、`DriverCertificateService`、`FreightAuditService`、`DriverManagementService` 构造函数新增 `AuditLogWriter` 参数；DI 与测试工厂同步更新。
- **平台授权辅助类**：`PlatformRoleAuthorization` 删除 `HasAnyRoleAsync` 与 `IsPlatformBackendAsync`，新增 `HasPermissionAsync`，保留 `EnsureActiveOperatorAsync` 与 `IsPlatformAdminAsync`。
- **无数据库结构变更**：不改表、不改约束、不改 EF 模型快照与 Migration；种子仅写入数据行。
- **启动不阻断**：种子执行失败仅记录错误日志，不影响应用启动。

## 6. 关键技术决策

- 权限判定集中在 `PlatformRoleAuthorization.HasPermissionAsync`，以 LINQ join 四表实现，避免在业务服务中散落角色编码判断。
- 失败审计统一 `ModuleCode = 目标模块`、`ActionCode = ACCESS_DENIED`、`ActionResult = Failure`、`ActorType = NormalUser`，`ActorUserId` 记录调用者。
- RBAC 管理接口的查询类拒绝使用目标动作编码（如 `RBAC_QUERY`、`ROLE_CREATE` 等）而非 `ACCESS_DENIED`，以便与业务模块的权限拒绝区分；`ModuleCode` 固定 `RBAC`。
- 默认映射只在角色首次创建时写入，重启不回填已撤销权限。
- 首个管理员由启动配置指定，审计以 `ActorType = System`、`ActorUserId = null` 记录。

## 7. 验证方式

- `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- 单元测试全量通过（含新增 `RbacRulesTests` 6 项）。
- 集成测试全量通过（含新增 RBAC 种子、管理与权限判定测试）。
- `openspec validate --all --strict` 通过。
- `dotnet ef migrations has-pending-model-changes` 无待变更。
