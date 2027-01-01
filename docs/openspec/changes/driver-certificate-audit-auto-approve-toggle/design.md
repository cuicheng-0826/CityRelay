# 设计：司机证件审核开关

## 1. 开关定义与默认状态

### 1.1 配置定义

| 项 | 值 |
|---|---|
| ConfigKey | `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED` |
| ConfigValue | `true` / `false`（大小写不敏感；读取时 `true` 与 `1` 视为开启；经 `SystemConfigurationRules` 秘密拦截，不命中） |
| ConfigGroup | `AUDIT` |
| ConfigDescription | 「司机证件人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。」 |
| 权限 | 创建/修改沿用 `SYSTEM_CONFIG_MANAGE`；入口为后台既有「系统配置」页（`AdminConfigView`），修改沿用既有配置审计 |

### 1.2 默认状态与兜底（默认关闭=自动通过）

配置行不随建库脚本预置（不改建库脚本）。`SystemConfigurationReader` 读取规则：

1. 查询 `ConfigKey = 'DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED' AND IsEnabled = 1` 的行；
2. 行存在且 `ConfigValue`（去首尾空白）为 `true`（大小写不敏感）或 `1` → 人工审核开启；
3. **其余情形（行不存在、`IsEnabled=false`、取值 `false/0` 或无法解析）→ 一律按人工审核关闭处理，即自动审核通过**；
4. 结论：**默认状态 = 关闭（自动审核通过）**。需要人工审核的环境由管理员显式创建配置并置 `true`。

> 提示：新部署环境默认自动通过。若某环境要求证件人工审核，必须在上线时创建该配置并置 `true`（README 部署注意项登记）。

## 2. 开关关闭时的行为（自动审核通过）

### 2.1 提交自动通过（`DriverCertificateService.SubmitAuditAsync`）

提交逻辑（校验证件归属、当前版本、状态为未提交/已拒绝、RowVersion 一致性）保持不变；在事务内读取开关，开关关闭时不再经过待审核态：

- `CertificateStatus = Approved`（不写 `Pending`）；
- `AuditRemark = "无需人工审核，系统自动通过"`（固定文案，无句号，与司机档案自动通过一致）；
- `AuditedByUserId = null`（系统自动）；`AuditedAt = UpdatedAt = now`；
- RowVersion 乐观并发校验保留（版本不一致仍返回 409）；
- 未提交与已拒绝（修改后或直接重新提交）两种可提交状态均适用自动通过；
- 历史版本（`IsCurrent = false`）仍拒绝提交，规则不变。

开关显式开启时沿用现有流程：状态置 `Pending`，`AuditedByUserId / AuditedAt / AuditRemark` 清空，等待人工审核。

### 2.2 资格联动与换发

- 自动通过后的证件为「审核通过」且满足有效期时，`DriverQualificationRules.IsCertificateEffective` 即时判定有效，司机报价资格中的证件项立即满足，无需等待人工审核；到期日为空或未到期均按既有规则；已过期证件仍不满足资格。
- 证件到期提醒（`ExpiringCertificates`）按到期日计算，不受开关影响。
- 换发（`CreateNewVersionAsync`）仍生成未提交的新版本；新版本提交时按当前开关状态决定自动通过或待审核；原版本待审核时的自动作废规则（「提交新版本，老版本自动作废」）保持不变。

### 2.3 存量待审核的一键自动通过

开关关闭瞬间可能已有证件停留在待审核。适配方案：

- 新增端点 `POST /api/driver-certificates/auto-approve-pending`（`DRIVER_AUDIT` 权限 + 活跃操作人校验）：
  - **仅当开关关闭时允许执行**；开关开启返回 400（「人工审核开关开启时不能批量自动通过。」）；
  - 事务内处理全部 `IsCurrent = true AND CertificateStatus = Pending` 的证件：置 `Approved`、写固定意见「无需人工审核，系统自动通过」、审核人为空、审核时间=当前时间；
  - 历史版本（`IsCurrent = false`）不处理；未提交/已通过/已拒绝证件不处理；不按司机状态过滤（审核接口本身不校验司机状态，与单条审核保持一致）；
  - 返回 `{ approvedCount }`；同一事务保证全成全败；
  - 写一条 `AuditLogs`（`ModuleCode=DRIVER`、`ActionCode=DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE`、`ResourceType=DRIVER`、摘要含处理数量），批量操作留痕。
- 开关关闭期间**人工审核入口保留**：`ReviewAsync` 不读开关、不改动——个别需要人工判断的待审核证件仍可逐条通过/拒绝；一键操作与逐条审核通过 RowVersion 乐观并发自然互斥。

## 3. 开关状态查询与前端

- `GET /api/driver-certificates/toggle`（`DRIVER_AUDIT` 权限）→ `{ manualAuditEnabled: boolean, pendingCount: number }`；`pendingCount` 为当前版本且待审核的证件数量，供面板决定是否展示一键按钮。
- `DriverCertificateAuditPanel.vue`：
  - 加载列表时同步加载开关状态；人工审核未启用（`manualAuditEnabled=false`，含默认状态）时顶部展示提示条「司机证件无需人工审核：新提交的司机证件将自动审核通过」；
  - 提示条内当 `pendingCount > 0` 时展示「一键自动通过全部待审核（{pendingCount}）」按钮（`ElMessageBox.confirm` 二次确认，成功后提示处理数量并刷新列表与开关状态）；开关开启时隐藏提示条与按钮；
  - 「系统配置」页（`AdminConfigView`）为开关唯一修改入口，面板只读不写。
- 司机端 `DriverCertificatesView.vue`：提交审核后重新加载列表，若该证件已为审核通过且审核人为空，提示「已提交，证件已自动审核通过」，否则提示「已提交审核」；列表审核意见列沿用既有「（系统自动）」后缀展示。
- 后台证件详情弹窗审核人一栏已对空审核人显示「系统自动」，无需改动。

## 4. 文案映射

| 场景 | 文案 |
|---|---|
| 自动通过固定审核意见（司机端与后台展示） | `无需人工审核，系统自动通过` |
| 一键操作在开关开启时被拒 | `人工审核开关开启时不能批量自动通过。` |
| 面板提示条（人工审核未启用，含默认状态） | 司机证件无需人工审核：新提交的司机证件将自动审核通过 |
| 一键成功 | `已自动通过 {n} 条待审核司机证件` |
| 无待审核可处理 | `当前没有待审核的司机证件` |
| 司机端提交后自动通过提示 | `已提交，证件已自动审核通过` |

## 5. 边界与取舍

- 复用 `Approved` 承载自动通过，以「审核人空 + 固定文案」与人工通过区分，不新增状态枚举、不改列表标签。
- 证件审核不产生独立流水（既有约束），自动通过记录体现在证件行的审核意见、审核人与审核时间；不复用 `DriverAuditRecords`（属于司机档案审核历史）。
- 读取无缓存：每次提交/查询/一键操作一次轻量查询，避免缓存失效复杂度。
- 开关在提交事务内读取；与配置修改并发时取读取瞬间的值，不存在部分通过风险。
- 批量一键操作对既有待审核证件不做逐条并发协商；与单条人工审核并发时由 RowVersion 并发检查保护，冲突方失败（无部分覆盖）。
- 不为车辆资料审核、车辆证件审核增加开关（变更范围外）。
