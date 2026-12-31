# 变更提案：文件管理、系统配置与审计（DB13）

## 1. 变更背景

R3.1 的 `FileRecords`、`SystemConfigurations`、`AuditLogs` 三张表及其 EF Core 配置、初始 Migration 已落地，但应用层没有任何能力：

- 文件上传、存储、查询、访问授权、删除均无服务实现；既有业务模块只能引用测试中直接插入的 `FileRecords` 记录。
- 文件枚举存在两处未定义语义：`FileCategory` 6—9 为 `Reserved6`—`Reserved9` 占位、`FileStatus = 3` 代码按「已归档」占位而表文档写「存储异常」。
- `SystemConfigurations` 无配置创建、修改、查询能力，无秘密凭据拦截，无并发控制。
- `AuditLogs` 无写入与查询能力；`PlatformRoleCodes`、`DomainValidationLimits` 两个常量类已存在但无任何引用；DB08 成交操作（`REQ-DEAL-013` 要求的「审计记录」）尚未接入。
- `CityRelayDbContext` 对审计日志的只增约束仅停留在文档层面，没有持久化保护。

## 2. 变更目标

1. 实现文件管理：上传校验（内容识别、MIME 一致性、扩展名匹配、分类白名单、大小上限、SHA-256 摘要）、本地文件存储、元数据与内容查询、基于「上传者 + 后台角色」的访问授权、逻辑删除与业务引用检查。
2. 实现系统配置管理：创建、修改、查询，仅平台管理员可写、管理员与审核员可读，秘密凭据拦截，`RowVersion` 并发控制。
3. 实现审计能力：统一的 `AuditLogWriter`、请求上下文 `TraceId`/客户端信息采集、摘要脱敏、审计查询，以及 DbContext 层的审计日志只增保护。
4. 把 DB08 成交操作（创建、申请解除、确认解除、拒绝解除、管理员取消）接入审计日志，关闭 `REQ-DEAL-013` 的审计遗留。
5. 落实已确认的文件口径：`FileCategory` 1—5 开放、6—9 拒绝写入；`FileStatus = 3` 为存储异常。
6. 接入 `PlatformRoleCodes` 与 `DomainValidationLimits` 常量，不改变既有模块行为。

## 3. 范围

### 3.1 包含

- 领域规则：`FileRules`、`SystemConfigurationRules`、`AuditLogRules`、`AuditLogCodes`。
- 枚举调整：`FileStatus.Archived` 更名为 `FileStatus.StorageError`；`FileCategory` 维持 1—5 并明确 6—9 未开放。
- 应用层契约：`IRequestContext`、`IFileService`、`IFileStorage`、`ISystemConfigurationService`、`IAuditLogService` 及模型。
- 基础设施：`LocalFileStorage`、`FileService`、`SystemConfigurationService`、`AuditLogWriter`、`AuditLogService`、平台后台角色判定、`CityRelayDbContext` 审计只增保护。
- Web API：`FileController`（`api/files`）、`SystemConfigController`（`api/system-configs`）、`AuditLogController`（`api/audit-logs`）、`HttpRequestContext`；`CityRelayControllerBase` 增加 403 映射；`Program.cs` 注册。
- 既有模块衔接：报价接受与成交解除/取消写入审计日志；接入 `DomainValidationLimits`。
- 自动化测试：领域规则单元测试；文件、配置、审计、成交审计集成测试。

### 3.2 不包含

- 后台完整 RBAC 权限矩阵（角色/权限分配、权限码判定）；本次仅按 `UserRoles` → `Roles` 的已启用角色编码做最小权限判定。
- 对象存储提供方实现；`FileStorageProvider.ObjectStorage` 保留枚举值，当前仅实现本地文件系统。
- 短期签名访问地址；文件内容通过已认证接口在权限校验后直接流式返回。
- 文件归档状态；`FileStatus = 3` 已确认为存储异常，不提供归档能力。
- 独立物理文件清理任务；逻辑删除时同步尽力清理物理文件，失败不回滚。
- 数据库结构、EF 模型快照与 Migration 变更：本次无结构变化。

## 4. 兼容性要求

- 不新增、不删除、不重编号任何数据表；不修改 R3.1 基线 SQL 脚本。
- 文件枚举仅重命名 C# 成员 `Archived` → `StorageError`，取值仍为 3，列类型与 CHECK 约束不变。
- 既有模块对 `FileRecords` 的读取语义不变；新增文件服务写入的记录可被既有头像、证件、货源附件服务直接引用。
- 报价接受与成交操作的业务输出不变，仅在同一事务内新增 `AuditLogs` 行。
- `QuotationManagementService`、`FreightDealService` 构造函数各增加 `AuditLogWriter` 参数，依赖注入与测试工厂同步更新。

## 5. 已确认的业务语义

以下四项由项目负责人于 2026-12-31 确认：

| 项 | 结论 |
| --- | --- |
| `FileCategory` 6—9 | 维持现有代码 1—5 收敛分类（1 头像、2 司机证件、3 车辆证件、4 货源图片、5 货源资料），6—9 保留不开放，上传接口拒绝写入 |
| `FileStatus = 3` | **存储异常**（与 DB13 表文档一致）：物理文件缺失或读取失败时标记为 3 且不可访问；删除为逻辑删除（2），不提供归档状态 |
| 本阶段范围 | 文件管理 + 审计 + 系统配置一次完成，DB13 整体收口 |
| 文件访问权限 | 上传者本人 + 持有已启用 `PLATFORM_ADMIN` / `PLATFORM_AUDITOR` 角色的账户；其他用户一律拒绝 |

### 文件访问与操作权限矩阵

| 操作 | 上传者本人 | 平台管理员 | 平台审核员 | 其他用户 |
| --- | --- | --- | --- | --- |
| 上传文件 | 可作为上传者 | 可作为上传者 | 可作为上传者 | 可作为上传者 |
| 查询本人文件列表/元数据 | 允许 | 允许 | 允许 | 仅本人范围 |
| 查询全部文件/他人文件 | — | 允许 | 允许 | 拒绝 |
| 下载文件内容 | 允许 | 允许 | 允许 | 拒绝 |
| 删除文件 | 允许 | 允许 | 拒绝 | 拒绝 |
| 创建/修改系统配置 | — | 允许 | 拒绝 | 拒绝 |
| 查询系统配置 | — | 允许 | 允许 | 拒绝 |
| 查询审计日志 | — | 允许 | 允许 | 拒绝 |

> 文件上传为普通用户操作，审计 `ActorType = 1`；上传者本人下载/删除记为 `1`；后台角色访问或删除他人文件记为 `2`。

## 6. 关键技术决策

### 6.1 文件内容识别与校验

- 依据文件头魔数识别 JPEG / PNG / WebP / PDF，不信任客户端 MIME。
- 客户端声明 MIME 去除参数后必须与识别结果一致；扩展名必须与识别结果匹配（`.jpg/.jpeg`、`.png`、`.webp`、`.pdf`）。
- 分类白名单：头像与货源图片允许 JPEG/PNG/WebP；司机/车辆证件允许 JPEG/PNG/PDF；货源资料允许 JPEG/PNG/WebP/PDF。
- 读取过程按配置上限流式累计，超限即拒绝，不完整文件不落盘。

### 6.2 存储定位

- `StoredFileName = FileNo + 扩展名`；`StoragePath = {分类目录}/{yyyy}/{MM}/{StoredFileName}`，均由服务端生成。
- 本地存储根路径、容器名、大小上限由 `FileStorage：LocalRoot / Container / MaxFileSizeBytes` 配置（默认 `AppContext.BaseDirectory/file-storage`、`cityrelay-files`、10 MiB）。
- 写入前校验完整路径位于存储根目录之内，拒绝绝对路径与路径穿越。
- 上传流程先写物理文件再写数据库；数据库保存失败时尽力删除刚写入的物理文件。

### 6.3 审计写入与事务一致性

- `AuditLogWriter.Add` 把审计行加入当前 DbContext，随业务变更在同一次 `SaveChanges` / 事务中提交（文件上传、删除、配置创建/更新、报价接受、成交状态变更）。
- `AuditLogWriter.WriteAsync` 仅用于无挂起变更的失败审计（无权限访问、引用阻止删除、配置拒绝等）。
- `TraceId` 由 `IRequestContext` 提供：HTTP 请求取 `Activity.Current.TraceId`，回退 `HttpContext.TraceIdentifier`；缺失时由写入器生成 32 位 GUID。客户端 IP、User-Agent 同样来自请求上下文并在写入前按列宽截断。
- `AuditOperatorType`：普通用户与上传者本人操作为 `1`，平台后台管理类操作为 `2`，系统任务为 `3` 且要求 `ActorUserId` 为空。
- 摘要脱敏：对 `password=`、`token=`、`Bearer`、JWT、连接串片段、私钥标记做掩码，合并换行并截断至 1000 字符。
- `CityRelayDbContext` 重写 `SaveChanges` / `SaveChangesAsync`，检测 `AuditLog` 处于 `Modified` 或 `Deleted` 状态时直接抛出 `InvalidOperationException`。

### 6.4 角色判定与常量接入

- `PlatformRoleAuthorization` 通过 `UserRoles` → `Roles` 判定角色编码与启用状态，角色编码引用 `PlatformRoleCodes.PlatformAdmin` / `PlatformRoleCodes.PlatformAuditor`。
- `QuotationManagementService` 的初始议价轮次引用 `DomainValidationLimits.MinimumNegotiationRound`；`VehicleManagementService` 的车型校验引用 `MinimumVehicleTypeCode` / `MaximumVehicleTypeCode`，不改变现有行为。

### 6.5 错误映射

- `KeyNotFoundException` → 404；`ArgumentException` / `InvalidOperationException` → 400；`UnauthorizedAccessException` → 403（控制器基类新增映射）；`DbUpdateConcurrencyException` → 409。
- 配置文件下载使用独立动作映射，并设置 `Cache-Control: private, no-store`。

## 7. 与既有模块的衔接

| 既有模块 | 衔接点 |
| --- | --- |
| DB08 成交 | `QuotationManagementService.AcceptAsync` 同事务写入 `DEAL_CREATE`；`FreightDealService` 四类写操作写入对应审计 |
| DB01/04/05/06 文件引用 | 删除文件前检查 `Users.AvatarFileId`、`DriverCertificates.FrontFileId/BackFileId`、`VehicleCertificates.FileId`、`FreightAttachments.FileId` |
| DB01 用户状态 | 文件、配置、审计服务均校验操作人账户存在且状态正常 |
| DB03 角色权限 | 最小后台角色判定接入 `PlatformRoleCodes`；完整 RBAC 仍待后续变更 |
| DB07 报价 | `QuotationManagementService` 构造函数增加 `AuditLogWriter`，其余行为不变 |

## 8. 遗留与待确认

1. 完整后台 RBAC 权限判定未落地，当前按已启用角色编码放行，不校验 `Permissions`/`RolePermissions` 权限码。
2. 对象存储提供方仅保留抽象与枚举值，未实现具体存储适配。
3. 短期签名访问地址未实现，当前以已认证接口 + 每次权限校验返回内容。
4. 业务失败审计的写入若同时发生数据库不可用，会覆盖原始业务异常以外的异常路径未做额外降级；HTTP 请求上下文之外的 `TraceId` 生成以单次操作为粒度。
5. 物理文件与数据库之间无分布式事务：数据库保存失败会尽力清理物理文件，极端情况下可能残留无法关联的物理文件，需要后续清理任务。

## 9. 验证方式

- 构建：`dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- 单元测试：新增文件规则、配置规则、审计规则测试全部通过。
- 集成测试：文件上传/校验/授权/下载/存储异常/删除引用检查/删除清理、配置权限/秘密拦截/唯一键/并发、审计写入/脱敏/筛选/只增保护、成交操作审计全部通过。
- `openspec validate --all --strict` 通过。
- `dotnet ef migrations has-pending-model-changes` 无待变更（无结构变化）。
