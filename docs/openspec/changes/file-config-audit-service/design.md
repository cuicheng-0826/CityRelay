# 设计说明：文件管理、系统配置与审计（DB13）

## 1. 分层与组件

| 层 | 组件 | 职责 |
| --- | --- | --- |
| Domain | `FileRules` | 分类开放判定、魔数识别、MIME/扩展名/大小校验、存储路径生成 |
| Domain | `SystemConfigurationRules` | 配置键/分组/值/说明格式校验与秘密凭据识别 |
| Domain | `AuditLogRules` | 操作主体一致性、链路标识规范化、摘要脱敏与截断 |
| Domain | `AuditLogCodes` | 审计模块、动作、资源类型编码常量 |
| Domain | `FileStatus` / `FileCategory` | 确认后的状态与分类语义 |
| Application | `IRequestContext` | 请求链路标识、客户端 IP、User-Agent 抽象 |
| Application | `IFileService` / `IFileStorage` | 文件业务契约与文件本体存储抽象 |
| Application | `ISystemConfigurationService` | 系统配置管理契约 |
| Application | `IAuditLogService` | 审计日志查询契约 |
| Infrastructure | `LocalFileStorage` | 本地文件系统存储实现，路径规范化与越界校验 |
| Infrastructure | `FileService` | 上传校验、存储写入、授权访问、逻辑删除、失败审计 |
| Infrastructure | `SystemConfigurationService` | 配置增改查、权限、秘密拦截、并发与审计 |
| Infrastructure | `AuditLogWriter` | 审计实体构造、请求上下文填充、脱敏、同事务/独立写入 |
| Infrastructure | `AuditLogService` | 审计查询、权限校验、失败查询审计 |
| Infrastructure | `PlatformRoleAuthorization` | 账户状态与平台后台角色判定 |
| Infrastructure | `CityRelayDbContext` | 审计日志只增保护 |
| WebApi | `HttpRequestContext` | 基于 `HttpContext` 的请求上下文实现 |
| WebApi | `FileController` / `SystemConfigController` / `AuditLogController` | REST 接口与错误映射 |

## 2. 文件上传流程

1. 校验请求非空、分类为 1—5（`FileRules.EnsureOpenCategory`）、原始文件名合法（去客户端路径、长度 ≤ 255、无控制字符）。
2. 校验操作人账户存在且状态为正常。
3. 流式读取内容，累计长度超过 `MaxFileSizeBytes` 立即抛出 `ArgumentException`；空内容同样拒绝。
4. 魔数识别实际内容类型，必须在分类白名单内。
5. 客户端声明的 MIME（去参数、转小写）必须存在且与实际类型一致。
6. 扩展名（小写、带前导点）必须与内容类型匹配。
7. 生成 `FileNo = F + UTC(yyyyMMddHHmmss) + 12 位随机十六进制`、`StoredFileName`、`StoragePath`。
8. 写入物理文件成功后，新增 `FileRecord`（含 SHA-256、UTC 时间）与上传成功审计行，一次 `SaveChanges` 提交。
9. 保存失败时若已写入物理文件则尽力删除；唯一约束冲突转换为可读业务错误。

## 3. 文件存储路径与容器

- 容器：`FileStorageOptions.Container`（默认 `cityrelay-files`），对应 `FileRecords.StorageContainer`。
- 物理路径：`{LocalRoot}/{Container}/{StoragePath}`。
- `StoragePath`：`{分类目录}/{yyyy}/{MM}/{StoredFileName}`，分类目录为 `avatars`、`driver-certificates`、`vehicle-certificates`、`freight-images`、`freight-attachments`。
- `LocalFileStorage` 拒绝空值、绝对路径、包含 `..` 导致越界的组合路径；`SaveAsync` 使用 `FileMode.CreateNew` 防止覆盖既有文件。

## 4. 文件访问与删除

### 4.1 查询与下载

- 元数据查询与列表：普通用户仅返回本人上传记录（忽略传入的 `UploadedByUserId`）；平台管理员/审核员可查看全部并按上传人筛选。
- 内容下载：校验操作人 → 文件存在 → 上传者本人或后台角色 → 状态必须为正常（1）。
- 状态为已删除（2）或存储异常（3）时拒绝访问。
- 物理文件缺失或读取抛 `IOException` 时，将状态置为 `StorageError`（3）并写入失败审计，与状态更新同一次保存。

### 4.2 删除

- 权限：上传者本人或平台管理员；审核员与其他用户拒绝并写入失败审计。
- 引用检查表：`Users.AvatarFileId`、`DriverCertificates.FrontFileId/BackFileId`、`VehicleCertificates.FileId`、`FreightAttachments.FileId`。
- 有引用：写入失败审计后抛出 `InvalidOperationException`，文件状态不变。
- 无引用：置 `FileStatus = Deleted`、`DeletedAt = UtcNow`，写入成功审计，一次保存后尽力删除物理文件。
- 已删除状态重复删除抛出 `InvalidOperationException`。

## 5. 审计日志

### 5.1 请求上下文

- `HttpRequestContext.TraceId`：`Activity.Current?.TraceId.ToHexString()`，否则 `HttpContext.TraceIdentifier`；两者均无返回 null。
- `ClientIp`：`HttpContext.Connection.RemoteIpAddress?.ToString()`。
- `UserAgent`：`Request.Headers.UserAgent.ToString()`。
- 测试与后台任务可实现 `IRequestContext`；写入器对空 `TraceId` 生成 32 位十六进制 GUID。

### 5.2 写入方式

- `Add(entry)`：构造 `AuditLog` 并 `Add` 到当前上下文，用于与业务保存/事务同提交。
- `WriteAsync(entry)`：`Add` 后立即 `SaveChangesAsync`，仅用于无其他挂起变更的失败审计。
- 写入前执行：`ValidateActor`、必填编码校验与截断、`SanitizeSummary`、UTC `CreatedAt`。

### 5.3 只增保护

`CityRelayDbContext.SaveChanges` 与 `SaveChangesAsync(bool, CancellationToken)` 在保存前检查 `ChangeTracker.Entries<AuditLog>()`，存在 `Modified` 或 `Deleted` 时抛出 `InvalidOperationException("审计日志只允许新增，不允许修改或删除。")`。

### 5.4 查询

- 权限：平台管理员或平台审核员；未授权写入失败审计（`Module = AUDIT_LOG`、`Action = AUDIT_LOG_QUERY`）后抛出 `UnauthorizedAccessException`。
- 筛选：`TraceId`、`ActorUserId`、`ActorType`、`ModuleCode`、`ActionCode`、`ResourceType`、`ResourceId`、`ActionResult`、`CreatedFrom`、`CreatedTo`。
- 分页：页码 ≥ 1，每页 1—100；按 `CreatedAt DESC, Id DESC` 排序。

## 6. 系统配置

- 写操作（创建/修改）：仅 `PLATFORM_ADMIN`（已启用）可执行；失败时写入失败审计（`ActorType = NormalUser`，`ActionResult = Failure`）。
- 读操作（详情/列表）：`PLATFORM_ADMIN` 或 `PLATFORM_AUDITOR`。
- 创建：校验键格式与长度、分组、值、说明；检测秘密键名/秘密值；检查 `ConfigKey` 重复；唯一约束冲突兜底转换为业务错误。
- 修改：必须提供 `RowVersion`，以其作为并发原语；`ConfigKey` 不可变更；校验秘密后更新 `ConfigGroup/ConfigValue/ConfigDescription/IsEnabled/UpdatedAt/UpdatedByUserId`；并发冲突抛出 `DbUpdateConcurrencyException` 由控制器映射 409。
- 秘密识别：
  - 键名包含 `SECRET`、`PASSWORD`、`PASSWD`、`PWD`、`TOKEN`、`PRIVATE_KEY`、`CONNECTION_STRING`、`API_KEY`、`ACCESS_KEY`、`CREDENTIAL`、`SHAREDACCESSKEY` 等片段；
  - 值匹配 `password=`/`token=` 等赋值、`Bearer`、JWT、PEM 私钥、`Server=`/`Data Source=`/`User Id=` 等连接串片段。

## 7. 既有模块接入

- `QuotationManagementService`：构造注入 `AuditLogWriter`；`AcceptAsync` 在最终保存前写入 `DEAL_CREATE` 审计（`ActorType = 1`，资源为 `DealNo`）；`NegotiationRound` 初值引用 `DomainValidationLimits.MinimumNegotiationRound`。
- `FreightDealService`：构造注入 `AuditLogWriter`；四类写操作在各自事务保存前写入审计：`DEAL_CLOSE_REQUEST`（`1`）、`DEAL_CLOSE_CONFIRM`（`2`）、`DEAL_CLOSE_REJECT`（`2`）、`DEAL_ADMIN_CANCEL`（`2`）。
- `VehicleManagementService`：车型校验引用 `DomainValidationLimits.MinimumVehicleTypeCode` 与 `MaximumVehicleTypeCode`。

## 8. 测试策略

- 单元测试：`FileRulesTests`（8 项）、`SystemConfigurationRulesTests`（6 项）、`AuditLogRulesTests`（5 项）。
- 集成测试：
  - `FileServiceTests`：上传成功与物理/审计断言、伪造 MIME、未知内容/扩展名不匹配/保留分类/分类白名单、超限、操作人不可用、元数据权限、禁用角色、下载授权与审计、物理缺失标记存储异常、删除引用阻止（头像、货源附件）、删除成功与清理、管理员删除/非授权拒绝、列表范围与筛选分页、审计只增保护。
  - `SystemConfigurationServiceTests`：创建成功与审计、非管理员/审核员拒绝、重复键、秘密键/秘密值、更新与 RowVersion 并发、秘密值更新、非管理员更新、查询权限与筛选分页。
  - `AuditLogServiceTests`：查询筛选分页与拒绝审计、参数校验、写入器上下文填充与摘要脱敏、缺失 TraceId 生成与非法操作主体拒绝。
  - `DealAuditTests`：报价接受创建成交审计、解除申请与确认审计、拒绝解除与管理员取消审计。
