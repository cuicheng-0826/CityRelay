# 车辆证件审核链路与管理端后台审核设计

## 1. 技术约束

- C# / .NET 10 / ASP.NET Core Web API；EF Core 10 + SQL Server
- Vue 3 + TypeScript + Element Plus + Pinia + Vite（`src/cityrelay-web`）
- MSTest 单元测试与集成测试；集成测试须带 `src/CityRelay.IntegrationTests/.runsettings`
- 时间统一 UTC；并发令牌 `RowVersion` 使用乐观并发
- 不修改 R3.1 建库脚本，不新增数据库结构变更与 EF 迁移

## 2. 后端设计

### 2.1 服务接口与模型

`CityRelay.Application/Vehicles/Models/VehicleCertificateModels.cs` 新增：

- `ReviewVehicleCertificateRequest`：`byte[] RowVersion`、`string? AuditRemark`（拒绝时必填）。
- `PendingVehicleCertificateAuditItemDto`：`Id`、`CertificateNo`、`VehicleId`、`VehicleNo`、
  `PlateNumber`、`OwnerUserId`、`CertificateType`、`HasCertificateNumber`、`IssueDate`、
  `ExpiryDate`、`CertificateStatus`、`UpdatedAt`、`RowVersion`。
- `PendingVehicleCertificateAuditPageDto`：`Items`、`PageNumber`、`PageSize`、`TotalCount`。

`IVehicleCertificateService` 新增：

- `SubmitAuditAsync(ownerUserId, certificateId, rowVersion)`
- `ApproveAsync(auditorUserId, certificateId, request)`
- `RejectAsync(auditorUserId, certificateId, request)`
- `GetPendingPageAsync(auditorUserId, pageNumber, pageSize)`

### 2.2 服务实现（`VehicleCertificateService`）

构造函数新增 `AuditLogWriter` 依赖（DI 已注册）。

**提交审核 `SubmitAuditAsync`**：

1. `rowVersion` 必须为 8 字节，否则抛 `ArgumentException("证件版本信息无效。")`。
2. 查询证件并包含所属车辆；不存在或车辆所有人不是当前用户，抛
   `KeyNotFoundException("车辆证件不存在或无权操作。")`（映射 404）。
3. 非当前版本（`IsCurrent = false`）抛 `InvalidOperationException("历史版本证件不允许提交审核。")`。
4. 车辆状态非正常（禁用/已注销）抛 `InvalidOperationException("车辆当前状态不允许提交证件审核。")`。
5. 当前状态非未提交（1）或已拒绝（4）抛 `InvalidOperationException("当前证件状态不允许提交审核。")`。
6. `rowVersion` 与数据库不一致抛 `DbUpdateConcurrencyException`（映射 409）。
7. 状态置为待审核（2），清空 `AuditedByUserId`、`AuditedAt`、`AuditRemark`，更新 `UpdatedAt`。

**审核通过/拒绝**：

- `ApproveAsync` 委托 `ReviewAsync(..., Approved)`；`RejectAsync` 先校验
  `AuditRemark` 非空（否则 `ArgumentException("审核拒绝必须填写审核意见。")`），
  再委托 `ReviewAsync(..., Rejected)`。
- `ReviewAsync` 校验顺序：
  1. 请求非空、`RowVersion` 为 8 字节；
  2. `EnsureVehicleAuditPermissionAsync`（账户有效 + `VEHICLE_AUDIT`）；
  3. 证件存在（否则 `KeyNotFoundException("车辆证件不存在。")`）；
  4. 当前版本（否则 `InvalidOperationException("历史版本证件不允许审核。")`）；
  5. 状态为待审核（2）（否则 `InvalidOperationException("证件当前不在待审核状态，不能执行审核。")`）；
  6. `RowVersion` 一致（否则 `DbUpdateConcurrencyException`）；
  7. 写入目标状态、`AuditRemark`（Trim，空白归一为 `null`）、`AuditedByUserId`、
     `AuditedAt`、`UpdatedAt`。
- 审核拒绝与通过均不写审核历史表（`VehicleAuditRecords` 仅用于车辆资料审核），
  证件行保留最近一次审核信息，与司机证件保持一致。

**待审核分页 `GetPendingPageAsync`**：

- `pageNumber < 1`、`pageSize < 1` 或 `> 100` 抛 `ArgumentOutOfRangeException`；
- 先校验 `VEHICLE_AUDIT` 权限；
- 查询 `IsCurrent && CertificateStatus == Pending`，按 `UpdatedAt`、`Id` 升序分页；
- 投影时关联 `Vehicle` 获取 `VehicleNo`、`PlateNumber`、`OwnerUserId`，
  `HasCertificateNumber` 以密文是否为空判定，不返回密文、摘要或明文。

**权限与失败审计 `EnsureVehicleAuditPermissionAsync`**：

- 先 `PlatformRoleAuthorization.EnsureActiveOperatorAsync`（账户不存在抛 `KeyNotFoundException("操作人不存在。")`，
  账户不可用抛 `InvalidOperationException("操作人账户不可用。")`）；
- 再 `HasPermissionAsync(..., PlatformPermissionCodes.VehicleAudit)`；
- 无权限时写入 `AuditLogs`：`ModuleCode = VEHICLE`、`ActionCode = ACCESS_DENIED`、
  `ResourceType = VEHICLE`、`ResourceId = certificateId`（查询待审核列表时为 `null`）、
  `ActionResult = Failure`、`ActorType = NormalUser`，摘要
  「无权{操作}（缺少 VEHICLE_AUDIT 权限），已拒绝。」；
  随后抛 `UnauthorizedAccessException("无权执行车辆证件审核操作。")`（映射 403）。

**拒绝后修改清空审核字段**：`UpdateAsync` 在 `Rejected → NotSubmitted` 分支同时将
`AuditRemark`、`AuditedByUserId`、`AuditedAt` 置为 `null`，与司机证件一致。

### 2.3 控制器（`VehicleCertificateController`）

路由 `api/vehicle-certificates`，继承 `CityRelayControllerBase`（异常映射：
`KeyNotFoundException → 404`、`UnauthorizedAccessException → 403`、
`ArgumentException/InvalidOperationException → 400`、`DbUpdateConcurrencyException → 409`）。

| 方法 | 路由 | 说明 |
| --- | --- | --- |
| POST | `vehicles/{vehicleId:long}` | 新增当前版本证件，返回证件 ID |
| PUT | `{certificateId:long}` | 修改未提交/已拒绝的当前版本 |
| POST | `{certificateId:long}/versions` | 换发新版本，返回新证件 ID |
| POST | `{certificateId:long}/audit?rowVersion=...` | 本人提交审核（`rowVersion` 为查询参数） |
| GET | `pending?pageNumber=&pageSize=` | 待审核分页（`VEHICLE_AUDIT`） |
| POST | `{certificateId:long}/approve` | 审核通过（`VEHICLE_AUDIT`） |
| POST | `{certificateId:long}/reject` | 审核拒绝（`VEHICLE_AUDIT`，意见必填） |
| GET | `{certificateId:long}` | 本人证件详情，不存在或非本人 404 |
| GET | `vehicles/{vehicleId:long}` | 本人车辆全部证件版本（含历史），不存在或非本人 404 |

字面量路由 `pending` 与 `{certificateId:long}` 因 `long` 约束不冲突。

### 2.4 权限码与角色

不新增权限码。`RbacRules.DefaultPermissions` 中 `VEHICLE_AUDIT` 权限的说明补充车辆证件审核，
平台审核员与平台管理员默认拥有该权限。

## 3. 前端设计

- `types/enums.ts`：新增 `VehicleCertificateStatus`（1 未提交、2 待审核、3 已通过、4 已拒绝、5 已过期）
  与 `VehicleCertificateStatusLabels`。
- `types/models.ts`：新增 `VehicleCertificateDto`、`VehicleCertificateListDto`、
  `CreateVehicleCertificateRequest`、`UpdateVehicleCertificateRequest`、
  `PendingVehicleCertificateAuditItemDto`、`PendingVehicleCertificateAuditPageDto`；
  审核处理复用 `ReviewRequest`（`rowVersion` + 可选 `auditRemark`）。
- `api/index.ts`：新增车辆证件新增、修改、换发、提交审核、详情、按车辆查询，
  以及待审核分页、通过、拒绝函数。
- `views/admin/VehicleCertificateAuditPanel.vue`：待审核列表展示证件编号、证件类型、车牌号、
  车辆编号、车主用户、证件号码填写情况、签发日期、到期日期、审核状态、提交时间与操作；
  审核弹窗展示车牌号、证件类型、到期日期与审核意见（拒绝必填，最多 500 字符）；
  提交时原样回传列表项 `rowVersion`。
- `views/admin/AdminAuditView.vue`：在「车辆审核」「司机审核」之后新增「车辆证件审核」标签页，
  可见条件为 `VEHICLE_AUDIT`；默认标签页逻辑保持不变。
- 车主端新增 `views/vehicle/VehicleCertificatesView.vue`：与 `DriverCertificatesView.vue` 同构
  （车辆下拉选择、表格列与操作按钮、三类弹窗、`ElMessageBox.confirm` 提交审核、统一错误提示），
  差异点为单证件照 `fileId`（复用 `FileUploadField`，分类 `VehicleCertificate`）与禁用/注销两种
  不可维护状态的提示文案；路由 `vehicles/certificates`，侧边栏「车辆证件」入口与高亮。

## 4. 测试设计

- 新增 `src/CityRelay.IntegrationTests/Vehicles/VehicleCertificateAuditTests.cs`（21 项）：
  提交审核状态流转与审核信息清空、已拒绝重新提交、非本人提交、已通过状态提交被拒、
  历史版本提交被拒、过期 `rowVersion` 并发冲突、禁用车辆提交被拒、非法 `rowVersion`；
  审核通过记录审核人与去掉首尾空白的意见、审核拒绝记录拒绝与意见、拒绝缺少意见被拒、
  非待审核不可审核、历史版本不可审核、过期 `rowVersion` 并发冲突、证件不存在、
  无 `VEHICLE_AUDIT` 权限 403 等效异常与 `ACCESS_DENIED` 失败审计且证件保持待审核、
  审核人账户被禁用、被拒绝后修改清空审核字段、待审核分页仅含当前待审核证件并含车辆信息、
  待审核分页权限拒绝与分页参数非法。
- 更新 `VehicleCertificateServiceTests.CreateService` 为服务注入 `AuditLogWriter`。

## 5. 兼容性与风险

- 无数据库结构变更、无 EF 迁移，`has-pending-model-changes` 应无待变更。
- 现有车辆证件数据状态不变；`CertificateStatus = 2` 的记录在本次上线后可在后台待审核列表看到。
- 不改变司机证件后端行为，仅统一车辆证件被拒绝修改后的审核字段清理。
- 车主端暂无车辆证件管理页面，链路的车主侧通过既有服务层与新增 HTTP 接口完成；
  后台审核页面为本次交付的界面入口。
