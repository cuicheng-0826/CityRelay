# 设计：车辆资料与车辆证件审核开关

## 1. 开关定义与默认状态

### 1.1 配置定义

| 项 | 车辆资料开关 | 车辆证件开关 |
|---|---|---|
| ConfigKey | `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` | `VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED` |
| ConfigValue | `true` / `false`（大小写不敏感；读取时 `true` 与 `1` 视为开启） | 同左 |
| ConfigGroup | `AUDIT` | `AUDIT` |
| ConfigDescription | 车辆资料人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。 | 车辆证件人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。 |
| 权限 | 创建/修改沿用 `SYSTEM_CONFIG_MANAGE`（后台审核管理页开关控制区或系统配置页） | 同左 |

### 1.2 默认状态与兜底（默认关闭=自动通过）

配置行不随建库脚本预置（不改建库脚本）。`SystemConfigurationReader` 读取规则与司机审核开关一致：

1. 查询 `ConfigKey = 对应键 AND IsEnabled = 1` 的行；
2. 行存在且 `ConfigValue`（去首尾空白）为 `true`（大小写不敏感）或 `1` → 人工审核开启；
3. 其余情形（行不存在、`IsEnabled=false`、取值 `false/0` 或无法解析）→ 一律按人工审核关闭处理，即自动审核通过；
4. 结论：**默认状态 = 关闭（自动审核通过）**。需要人工审核的环境由管理员显式开启开关。

## 2. 开关关闭时的行为（自动审核通过）

### 2.1 车辆资料提交自动通过（`VehicleAuditService.SubmitAsync`）

在既有提交事务内读取开关，开关关闭时不再经过待审核态：

- `AuditStatus = Approved`，`LastAuditRemark = "无需人工审核，系统自动通过"`，`LastAuditedByUserId = null`，`LastAuditedAt = UpdatedAt = now`；
- 新增一条 `VehicleAuditRecords`：`AuditAction = Approved`，`PreviousAuditStatus = 提交前状态`，`CurrentAuditStatus = Approved`，`AuditRemark = 固定文案`，`OperatorUserId = ownerUserId`，`OperatorType = NormalUser`；
- 未提交与已拒绝（重新提交）两种可提交状态均适用自动通过；已注销车辆仍拒绝提交；`RowVersion` 乐观并发校验保持。

开关显式开启时沿用现有流程：状态置 `Pending`，清空最近审核信息，审核记录按原规则写 `Submitted`/`Resubmitted`。

### 2.2 车辆证件提交自动通过（`VehicleCertificateService.SubmitAuditAsync`）

提交前置校验（归属、当前版本、车辆正常、状态为未提交/已拒绝、RowVersion 一致）保持不变；读取开关后：

- 开关关闭：`CertificateStatus = Approved`，`AuditRemark = "无需人工审核，系统自动通过"`，`AuditedByUserId = null`，`AuditedAt = UpdatedAt = now`；
- 开关开启：沿用现有流程置 `Pending` 并清空审核信息。

车辆证件换发规则不变；新版本提交按当前开关状态处理；自动通过且未过期的证件即时满足车辆证件资格项。

### 2.3 存量待审核的一键自动通过

- 车辆资料：`POST /api/vehicle-audits/auto-approve-pending`（`VEHICLE_AUDIT` 权限 + 活跃操作人校验）：
  - 仅当车辆资料开关关闭时允许；开启返回 400「人工审核开关开启时不能批量自动通过。」；
  - 事务内处理 `AuditStatus = Pending AND VehicleStatus != Cancelled` 的车辆：置 `Approved`、固定意见、审核人空、审核时间=当前时间，并逐车新增 `VehicleAuditRecords`（`Approved`，`OperatorType = PlatformAdmin`，操作人为执行管理员）；
  - 写一条 `AuditLogs`（`ModuleCode=VEHICLE`、`ActionCode=VEHICLE_AUDIT_AUTO_APPROVE`、`ResourceType=VEHICLE`、摘要含处理数量），返回 `{ approvedCount }`。
- 车辆证件：`POST /api/vehicle-certificates/auto-approve-pending`（`VEHICLE_AUDIT` 权限 + 活跃操作人校验）：
  - 仅当车辆证件开关关闭时允许；开启返回 400 同文案；
  - 事务内处理 `IsCurrent = true AND CertificateStatus = Pending` 的证件：置 `Approved`、固定意见、审核人空、审核时间=当前时间；历史版本与其他状态不处理；不按车辆状态过滤（与单条审核一致）；
  - 写一条 `AuditLogs`（`ModuleCode=VEHICLE`、`ActionCode=VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE`、`ResourceType=VEHICLE`、摘要含处理数量），返回 `{ approvedCount }`。
- 开关关闭期间逐条人工审核入口保留；一键操作与逐条审核由 RowVersion 乐观并发自然互斥。

## 3. 开关状态查询与前端

- `GET /api/vehicle-audits/toggle`（`VEHICLE_AUDIT`）→ `{ manualAuditEnabled }`。
- `GET /api/vehicle-certificates/toggle`（`VEHICLE_AUDIT`）→ `{ manualAuditEnabled, pendingCount }`；`pendingCount` 为当前版本且待审核的证件数量。
- `VehicleAuditPanel.vue`：加载列表时同步加载开关状态；人工审核未启用时展示提示条「车辆资料无需人工审核：新提交的车辆资料将自动审核通过」，`total > 0` 时展示「一键自动通过全部待审核（{total}）」按钮（二次确认、成功提示数量并刷新）。
- `VehicleCertificateAuditPanel.vue`：加载时同步加载开关状态与待审核数量；未启用时展示提示条「车辆证件无需人工审核：新提交的车辆证件将自动审核通过」，`pendingCount > 0` 时展示一键按钮。
- 车主端：`VehicleDetailView.vue` 提交后若车辆状态为审核通过提示「已提交，车辆已自动审核通过」，否则「已提交审核」；`VehicleCertificatesView.vue` 提交后若该证件为审核通过且审核人为空提示「已提交，证件已自动审核通过」，否则「已提交审核」。
- 开关控制区（本次新增，位于后台「审核管理」页面内）：`AdminAuditView.vue` 在具备 `SYSTEM_CONFIG_MANAGE` 时展示「审核开关」卡片，包含司机档案、司机证件、车辆资料、车辆证件四个开关，逐项展示当前状态（需人工审核 / 自动审核通过）；切换时通过既有 `GET /api/system-configs`（关键字 `MANUAL_AUDIT_ENABLED`）读取配置，存在则 `PUT /api/system-configs/{id}` 更新值与启用状态，不存在则 `POST /api/system-configs` 以分组 `AUDIT` 创建，成功后刷新；失败由统一请求层提示。系统配置页保留为等价管理入口。

## 4. 文案映射

| 场景 | 文案 |
|---|---|
| 自动通过固定审核意见（车主端与后台展示） | `无需人工审核，系统自动通过` |
| 一键操作在开关开启时被拒 | `人工审核开关开启时不能批量自动通过。` |
| 车辆审核面板提示条 | 车辆资料无需人工审核：新提交的车辆资料将自动审核通过 |
| 车辆证件审核面板提示条 | 车辆证件无需人工审核：新提交的车辆证件将自动审核通过 |
| 一键成功（车辆） | `已自动通过 {n} 条待审核车辆` |
| 无待审核（车辆） | `当前没有待审核的车辆` |
| 一键成功（车辆证件） | `已自动通过 {n} 条待审核车辆证件` |
| 无待审核（车辆证件） | `当前没有待审核的车辆证件` |
| 车主端提交后自动通过提示 | `已提交，车辆已自动审核通过` / `已提交，证件已自动审核通过` |

## 5. 边界与取舍

- 复用 `Approved` 承载自动通过，以「审核人空 + 固定文案」与人工通过区分，不新增状态枚举、不修改列表标签。
- 车辆证件无独立审核流水，自动通过体现为证件行审核信息；车辆资料自动通过在既有 `VehicleAuditRecords` 留痕。
- 读取无缓存；开关在提交事务内读取，与配置修改并发时取读取瞬间的值。
- 审核开关控制区复用系统配置服务与审计（`CONFIG_CREATE` / `CONFIG_UPDATE`），不新增配置写入接口、不新增权限码。
