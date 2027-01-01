# 设计：司机档案审核开关

## 1. 开关定义与默认状态

### 1.1 配置定义

| 项 | 值 |
|---|---|
| ConfigKey | `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED` |
| ConfigValue | `true` / `false`（大小写不敏感；经 `SystemConfigurationRules` 秘密拦截，不命中） |
| ConfigGroup | `AUDIT` |
| ConfigDescription | 「司机档案人工审核开关：true=提交后需人工审核；false 或未配置=提交后系统自动审核通过（默认）。」 |
| 权限 | 创建/修改沿用 `SYSTEM_CONFIG_MANAGE`；入口为后台既有「系统配置」页（`AdminConfigView`） |

### 1.2 默认状态与兜底（默认关闭=自动通过）

配置行不随建库脚本预置（不改建库脚本）。`SystemConfigurationReader` 读取规则：

1. 查询 `ConfigKey = 'DRIVER_PROFILE_MANUAL_AUDIT_ENABLED' AND IsEnabled = 1` 的行；
2. 行存在且 `ConfigValue` 为 `true`（大小写不敏感）→ 人工审核开启；
3. **其余情形（行不存在、`IsEnabled=false`、取值 `false/0` 或无法解析）→ 一律按人工审核关闭处理，即自动审核通过**；
4. 结论：**默认状态 = 关闭（自动审核通过，2027-01-01 经用户确认调整）**。需要人工审核的场景由管理员显式创建配置并置 `true`。

> 提示：默认自动通过意味着新部署环境下司机提交档案即审核通过。若某环境要求人工审核，必须在上线时创建该配置并置 `true`；此行为已在 README 部署注意项中登记（实施阶段写入）。

## 2. 开关关闭时的行为（自动审核通过）

### 2.1 提交自动通过（`SubmitAsync` 分支）

提交事务内（`BeginTransactionAsync` 后）先读开关；开关关闭时不再经过待审核态：

- `driver.AuditStatus = Approved`（不写 `Pending`）；
- `LastAuditRemark = "无需人工审核，系统自动通过"`（固定文案，对「开关显式关闭」与「默认关闭」两种情形均准确，无句号）；
- `LastAuditedByUserId = null`（系统自动，与换发作废的「审核人为空=系统」识别模式一致）；
- `LastAuditedAt = UpdatedAt = now`；
- 审核历史新增一条：`AuditAction = Approved(2)`（CHECK IN (1,2,3,4) 约束下复用，不新增枚举值）、`PreviousAuditStatus = 提交前状态（NotSubmitted/Rejected）`、`CurrentAuditStatus = Approved`、`AuditRemark = 固定文案`、`OperatorUserId = 提交人`、`OperatorType = NormalUser`、`AuditRecordNo = DAR` 前缀，与提交在同一事务。

`AuditAction` 不使用 `Submitted` 记录本次提交（状态从未经过 Pending），历史呈现为「直接通过」单条记录；`PreviousAuditStatus` 保留提交前状态以还原轨迹。

### 2.2 资格联动

自动通过后 `DriverAuditStatus = Approved`，`DriverQualificationRules` 的司机资料审核项即时满足（证件项仍独立校验）——新司机建档 + 提交后即可报价（若证件已齐），无需等待人工。

### 2.3 存量待审核的一键自动通过

开关关闭瞬间可能已有档案停留在待审核。适配方案：

- 新增端点 `POST /api/admin/driver-audit/auto-approve-pending`（`DRIVER_AUDIT` 权限 + 活跃操作人校验）：
  - **仅当开关关闭时允许执行**，开关开启返回 400（「人工审核开关开启时不能批量自动通过」）；
  - 事务内将全部 `AuditStatus = Pending AND DriverStatus != Cancelled` 的档案置 `Approved`，写与 2.1 相同的固定意见与审核人空；审核记录 `OperatorUserId = 发起管理员`、`OperatorType = PlatformAdmin`；
  - 返回 `{ approvedCount }`；同一事务保证全成全败；RowVersion 由服务端直接覆写（批量场景不做逐条并发协商）；
  - 写一条 `AuditLogs`（ModuleCode=DRIVER，ActionSummary 含处理数量），批量操作留痕。
- 开关关闭期间**人工审核入口保留**：`ReviewAsync` 不读开关、不改动——个别需要人工判断的待审核档案仍可逐条通过/拒绝；一键操作与人工审核通过 RowVersion 乐观并发自然互斥。

## 3. 开关状态查询与前端

- `GET /api/admin/driver-audit/toggle`（`DRIVER_AUDIT` 权限）→ `{ manualAuditEnabled: boolean }`，供审核面板展示。
- `DriverAuditPanel.vue`：
  - 人工审核未启用（`manualAuditEnabled=false`，含默认状态）时顶部展示提示条「司机档案无需人工审核：新提交的司机档案将自动审核通过」，并提供「一键自动通过全部待审核」按钮（`ElMessageBox.confirm` 二次确认，成功后刷新列表并提示处理数量）；开关开启时隐藏两者；
  - 「系统配置」页（`AdminConfigView`）为开关唯一修改入口，面板只读不写，避免双入口。
- 司机端 `DriverProfileView` 无需改动：审核意见字段直接呈现固定文案「无需人工审核，系统自动通过」。

## 4. 文案映射

| 场景 | 文案 |
|---|---|
| 自动通过固定意见（司机端与后台展示） | `无需人工审核，系统自动通过` |
| 一键操作在开关开启时被拒 | `人工审核开关开启时不能批量自动通过。` |
| 面板提示条（人工审核未启用，含默认状态） | 司机档案无需人工审核：新提交的司机档案将自动审核通过 |
| 一键成功 | `已自动通过 {n} 条待审核司机档案` |
| 无待审核可处理 | `当前没有待审核的司机档案` |

## 5. 边界与取舍

- 复用 `Approved` 承载自动通过，以「审核人空 + 固定文案」与人工通过区分，后台列表无需新状态标签；审核历史仍完整可溯。
- 读取无缓存：每次提交一次轻量查询，量级可接受；避免缓存失效复杂度。
- 不为车辆/证件审核扩展开关（本变更范围外）。
- 开关在事务内读取（提交与一键操作各自事务），与配置修改并发时取读取瞬间的值，不存在部分通过风险。
