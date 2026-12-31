# 设计说明：后台 RBAC 权限判定、管理接口与审核接口收口

## 1. 分层与组件

| 层 | 组件 | 职责 |
| --- | --- | --- |
| Domain | `PlatformPermissionCodes` | 8 个模块级权限码常量与 `All` 清单 |
| Domain | `PlatformRoleCodes` | 两个内置角色编码与 `All` 清单 |
| Domain | `RbacRules` | 角色/权限编码、名称、说明、模块编码规范化；默认权限与默认角色定义；`GetDefaultPermissionCodes` |
| Domain | `AuditLogCodes` | 新增 `RBAC`/`DRIVER`/`VEHICLE`/`FREIGHT` 模块、角色权限管理与司机状态动作、相关资源类型 |
| Application | `IRbacService` / `RbacModels` | RBAC 管理契约与请求/视图模型（13 个服务方法） |
| Application | `IDriverManagementService` | 新增 `ChangeStatusByPlatformAsync` |
| Infrastructure | `PlatformRoleAuthorization` | 账户状态校验、权限码判定（四表 join）、平台管理员角色判定 |
| Infrastructure | `RbacService` | 角色/权限/角色权限/用户角色的查询与变更，含并发、唯一冲突与审计 |
| Infrastructure | `RbacSeeder` | 启动幂等种子、`BootstrapAdminUserIds` 解析与首个管理员授予 |
| Infrastructure | 各业务服务 | 车辆/司机/司机证件/货源审核、成交、文件、配置、审计、司机管理改权限码判定 |
| WebApi | `RbacController` | `api/rbac` 下 14 个端点 |
| WebApi | `DriverController` | 新增 `PUT api/drivers/{driverId}/platform-status` |
| WebApi | `Program.cs` | 注册 `IRbacService`，启动后执行种子（异常仅记日志） |

## 2. 权限判定链

`PlatformRoleAuthorization.HasPermissionAsync(dbContext, userId, permissionCode, ct)` 判定条件：

1. `UserRoles.UserId = userId`；
2. `Roles.IsEnabled = Enabled`；
3. `RolePermissions` 关联存在；
4. `Permissions.IsEnabled = true` 且 `Permissions.PermissionCode = permissionCode`。

调用方须先执行 `EnsureActiveOperatorAsync`（用户存在且 `UserStatus = Normal`；不存在抛 `KeyNotFoundException("操作人不存在。")`，非正常抛 `InvalidOperationException("操作人账户不可用。")`）。

`IsPlatformAdminAsync` 保留，仅用于文件删除的「管理员角色 + 权限码」双重条件：先取用户角色 ID 集合，再判断是否存在启用且编码为 `PLATFORM_ADMIN` 的角色。

## 3. 启动种子（`RbacSeeder`）

- 配置键：`Rbac:BootstrapAdminUserIds`；`ParseUserIds` 按 `,`、`;` 与空白分隔，仅保留可解析为正 `long` 的项。
- 角色：按 `RbacRules.DefaultRoles` 补齐缺失角色（`IsSystem = true`、启用）；已存在角色不更新属性。
- 权限：按 `RbacRules.DefaultPermissions` 补齐缺失权限（`IsEnabled = true`）。
- 映射：仅当角色为本次新建时，按默认权限清单写入 `RolePermissions`；已存在角色不回填被撤销或新增的映射。
- 首个管理员：对配置中的每个用户 ID，若用户存在且未持有 `PLATFORM_ADMIN`，写入 `UserRoles`（`AssignedByUserId = null`）并写一条 `ActorType = System`、`ActorUserId = null`、`ModuleCode = RBAC`、`ActionCode = USER_ROLE_ASSIGN`、`ResourceType = USER`、`ResourceId = userId` 的成功审计；用户不存在或已分配则跳过；唯一约束冲突时忽略。
- 幂等保证：重复执行不新增行、不重复写审计。种子本身不写审计。
- `Program.cs` 在 `app = builder.Build()` 后用独立作用域执行 `SeedAsync`，异常被捕获并记录错误日志，不阻断启动。

## 4. `RbacService`

- 统一前置校验 `EnsureRbacManagerAsync`：`EnsureActiveOperatorAsync` + `HasPermissionAsync(RbacManage)`；不通过时 `WriteAsync` 写失败审计（`ActorType = NormalUser`、`ActionResult = Failure`、`ModuleCode = RBAC`、`ActionCode` 为本次动作编码、`ResourceType` 为目标资源），随后抛 `UnauthorizedAccessException("无权管理后台角色与权限。")`。
- 动作编码：查询类使用 `RBAC_QUERY`，创建/修改/启停/分配/撤销各使用对应动作编码（`ROLE_CREATE`、`ROLE_UPDATE`、`ROLE_ENABLE`、`ROLE_DISABLE`、`PERMISSION_CREATE`、`PERMISSION_UPDATE`、`PERMISSION_ENABLE`、`PERMISSION_DISABLE`、`ROLE_PERMISSION_ASSIGN`、`ROLE_PERMISSION_REVOKE`、`USER_ROLE_ASSIGN`、`USER_ROLE_REVOKE`）。
- 创建角色/权限：先 `AnyAsync` 查重，冲突时写失败审计并抛 `InvalidOperationException("角色编码已存在。")` / `("权限编码已存在。")`；保存阶段唯一约束冲突（SQL 错误 2601/2627）时分离实体并转换同一消息。
- 修改角色与启停角色：要求非空 `RowVersion` 并以 `OriginalValue` 作为并发基准；捕获 `DbUpdateConcurrencyException` 后 `ChangeTracker.Clear()` 并抛可读消息「角色已被其他操作修改，请刷新后重试。」；状态未变化时直接返回且不写审计。
- 权限修改与启停：修改 `PermissionName`/`Description`；启停时状态未变化直接返回不写审计。
- 分配角色权限/用户角色：先校验目标存在（`KeyNotFoundException`），重复关联抛 `InvalidOperationException("角色已拥有该权限。")` / `("用户已分配该角色。")`，唯一冲突兜底转换为同一消息。
- 撤销角色权限/用户角色：关联不存在抛 `KeyNotFoundException("角色未分配该权限。")` / `("用户未分配该角色。")`；删除关联并写成功审计。
- 成功写操作与对应审计在同一次 `SaveChangesAsync` 提交。

## 5. 接口权限码判定映射

| 服务/操作 | 权限码 | 拒绝审计（Module / Action / ResourceType） |
| --- | --- | --- |
| 车辆待审核列表、审核通过/拒绝 | `VEHICLE_AUDIT` | `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` |
| 司机待审核列表与审核 | `DRIVER_AUDIT` | `DRIVER` / `ACCESS_DENIED` / `DRIVER` |
| 司机证件审核 | `DRIVER_AUDIT` | `DRIVER` / `ACCESS_DENIED` / `DRIVER` |
| 司机平台侧状态变更 | `DRIVER_AUDIT` | `DRIVER` / `ACCESS_DENIED` / `DRIVER` |
| 货源待审核列表与审核 | `FREIGHT_AUDIT` | `FREIGHT` / `ACCESS_DENIED` / `FREIGHT` |
| 成交确认解除/拒绝解除/管理员取消 | `DEAL_MANAGE` | `DEAL` / `ACCESS_DENIED` / `FREIGHT_DEAL` |
| 文件元数据、列表、内容访问（非上传者） | `FILE_MANAGE` | `FILE` / `FILE_ACCESS` / `FILE` |
| 文件删除（非上传者） | `PLATFORM_ADMIN` 角色 且 `FILE_MANAGE` | `FILE` / `FILE_DELETE` / `FILE` |
| 系统配置查询与写入 | `SYSTEM_CONFIG_MANAGE` | `SYSTEM_CONFIG` / 既有配置动作 / `SYSTEM_CONFIG` |
| 审计日志查询 | `AUDIT_LOG_VIEW` | `AUDIT_LOG` / `AUDIT_LOG_QUERY` / `AUDIT_LOG` |

- 各业务服务的拒绝审计均使用 `ActorType = NormalUser`、`ActionResult = Failure`、`ActorUserId = 调用者`。
- 文件访问授权口径：上传者本人直接放行；非上传者需 `FILE_MANAGE`；列表查询对无 `FILE_MANAGE` 的调用者自动限定为本人文件。

## 6. 平台侧司机状态处置

- 接口：`PUT api/drivers/{driverId}/platform-status?targetStatus=...&rowVersion=...`（`rowVersion` 为 Base64）。
- 服务：`IDriverManagementService.ChangeStatusByPlatformAsync(operatorUserId, driverId, targetStatus, rowVersion, ct)`。
- 校验顺序：`targetStatus` 枚举合法 → 仅允许 `Disabled`/`Normal`（否则 `ArgumentException("平台侧只支持禁用或恢复正常司机档案。")`）→ `rowVersion` 非空 → 账户正常 → `DRIVER_AUDIT` 权限。
- 业务校验：司机不存在抛 `KeyNotFoundException`；已注销不可变更；状态相同直接返回不写审计；变更使用 `RowVersion` 并发；成功写 `DRIVER_STATUS_CHANGE` 审计（`ResourceType = DRIVER`、`ResourceId = DriverNo`、`ActorType = PlatformAdmin`）。
- 用户侧 `ChangeStatusAsync` 继续拒绝禁用与恢复正常。

## 7. 既有测试与工厂调整

- `RbacTestHelper`：种子、创建普通用户、创建管理员/审核员（种子 + 角色分配）、分配角色（支持指定角色禁用）、审计写入器。
- `FileTestHelper.AssignRoleAsync` 委托 `RbacTestHelper.AssignRoleAsync`，使文件与配置测试共享 RBAC 种子与默认映射；`DealTestHelper.CreateAdministratorAsync` 改为 `RbacTestHelper.CreateAdminAsync`。
- 审核类测试的审核人由普通用户改为默认审核员；`GetPending*` 调用补审核人参数；服务构造补 `AuditLogWriter`。
- `SystemConfigurationServiceTests` 查询用例改为断言审核员被拒绝、管理员可查询。

## 8. 测试策略

- 单元测试：`RbacRulesTests`（6 项）——编码/名称/说明规范化正反例、默认权限 8 项唯一、默认角色映射（管理员全量、审核员 6 项不含系统配置与 RBAC）、未知角色默认权限为空。
- 集成测试：
  - `RbacSeedingTests`（4 项）：默认种子幂等与零审计、撤销默认权限不回填、Bootstrap 管理员授予与审计一次、`ParseUserIds` 容错。
  - `RbacServiceTests`（8 项）：角色创建与重复拒绝、角色修改与 `RowVersion` 并发、角色启停与幂等、权限创建/查询筛选/修改/启停、角色权限分配与撤销、用户角色分配与撤销、无 `RBAC_MANAGE` 拒绝与失败审计、禁用角色/禁用权限拒绝、禁用/不存在操作人拒绝。
  - `RbacPermissionEnforcementTests`（7 项）：车辆审核、货源审核、成交处置、文件访问与删除双重条件、管理员缺 `FILE_MANAGE` 删除拒绝、审计日志查询、司机平台侧状态变更的权限码判定、成功审计与失败审计。

## 9. 风险与应对

| 风险 | 说明 | 应对 |
| --- | --- | --- |
| 收紧后审核员能力下降 | 审核员默认不再可查询系统配置、不可删除他人文件 | 已在 proposal 第 4、5 节明示；如需恢复可由管理员为角色分配对应权限码 |
| `Role.IsEnabled` 默认值语义 | EF 配置 `HasDefaultValue(Enabled)`，CLR 默认值 `Disabled` 会被视为未设置 | 服务创建角色时显式赋值启用；测试中禁用角色采用先插入后更新或 `ExecuteUpdate` |
| 启动种子失败的可见性 | 异常仅写日志不阻断启动 | 日志明确记录「初始化后台角色与权限种子数据失败」；管理员接口可复查角色/权限清单 |
| 权限码判定无缓存 | 每次判定多一次 join 查询 | 当前规模可接受；后续如需缓存须在角色/权限/关联变更处失效 |
