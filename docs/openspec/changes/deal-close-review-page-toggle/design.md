# 设计：成交解除审核页签与人工审核开关

## 1. 开关定义与默认状态

### 1.1 配置定义

| 项 | 内容 |
|---|---|
| ConfigKey | `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` |
| ConfigValue | `true` / `false`（大小写不敏感；读取时 `true` 与 `1` 视为开启） |
| ConfigGroup | `AUDIT` |
| ConfigDescription | 成交解除人工审核开关：true=用户申请解除后进入待审核，需平台后台确认或拒绝；false 或未配置=申请解除后系统自动确认解除（默认）。 |
| 权限 | 创建/修改沿用 `SYSTEM_CONFIG_MANAGE`（后台审核管理页开关控制区或系统配置页） |

### 1.2 默认状态与兜底

与司机/车辆审核开关一致，由 `SystemConfigurationReader.IsDealCloseManualAuditEnabledAsync` 实时读库（无缓存）：

1. 查询 `ConfigKey = DEAL_CLOSE_MANUAL_AUDIT_ENABLED AND IsEnabled = 1` 的配置行；
2. 行存在且 `ConfigValue` 去空白后为 `true`（大小写不敏感）或 `1` → 人工审核开启；
3. 其余情形（行不存在、`IsEnabled=false`、取值 `false/0` 或无法解析）→ 关闭，即自动确认解除；
4. 后台「审核开关」控制区与系统配置页为开关管理入口。

## 2. 开关关闭时的行为（默认自动确认解除）

### 2.1 申请解除（`FreightDealService.RequestCloseAsync`）

在既有申请事务内读取开关（先完成原因/备注校验、权限与状态校验、行锁）：

- 开关关闭（默认）：不再停留于「解除待确认」，同一事务内完成：
  - `DealStatus = Cancelled(3)`；`ClosedAt = now`；`ClosedByUserId = 申请人（requesterUserId）`；`CloseReason = 申请原因`；清空 `CloseRequestedByUserId/At/Reason`；`UpdatedAt = now`（满足 `CK_FreightDeals_CloseFields`）。
  - 历史记录两条（`FreightDealRecords`，序号连续）：
    1. `CloseRequested(2)`：`PreviousDealStatus=Active`、`CurrentDealStatus=CancellationPending`、操作人为申请人（`Shipper`/`Driver`）、原因与备注同申请；
    2. `CloseConfirmed(3)`：`PreviousDealStatus=CancellationPending`、`CurrentDealStatus=Cancelled`、`OperatorType=System(3)`、`OperatorUserId=null`、`Reason=申请原因`、`Remark="无需人工审核，系统自动通过"`。
  - 审计日志两条：`DEAL/DEAL_CLOSE_REQUEST/DEAL`（`NormalUser`，申请人，摘要「申请解除成交记录 {DealNo}。」）与 `DEAL/DEAL_CLOSE_CONFIRM/DEAL`（`System`，`ActorUserId=null`，摘要「解除申请无需人工审核，系统自动确认解除成交记录 {DealNo}。」）。
  - 货源状态规则不变：解除后货源保持已成交，不自动重新开放。
- 开关开启：保持既有流程——`DealStatus=CancellationPending(2)`，写入申请字段，仅新增一条 `CloseRequested` 历史与一条 `DEAL_CLOSE_REQUEST` 审计。

**边界说明**：`FreightDeals.ClosedByUserId` 受 `NOT NULL` 与用户外键约束；申请时自动确认没有平台操作人，采用申请人作为 `ClosedByUserId` 以满足约束，历史与审计通过 `OperatorType/ ActorType=System` 与固定备注区分系统自动确认，不新增系统用户、不修改表结构。

### 2.2 存量待审核的一键自动确认

`POST /api/deals/close-review/auto-confirm-pending`（`DEAL_MANAGE` 权限 + 活跃操作人校验；失败写 `DEAL/ACCESS_DENIED/DEAL` 审计并返回 403「无权执行成交管理操作。」）：

- 仅当开关关闭时允许；开关开启时返回 400「人工审核开关开启时不能批量自动通过。」且不改写任何记录。
- 事务内以 `UPDLOCK, ROWLOCK` 读取 `DealStatus = CancellationPending` 的成交，逐条：
  - 置 `DealStatus=Cancelled`、`ClosedAt=now`、`ClosedByUserId=执行管理员`、`CloseReason=原申请原因（为空时取固定文案）`、清空当前申请字段；
  - 分配序号并新增 `CloseConfirmed` 历史：`OperatorType=PlatformAdmin`、`OperatorUserId=执行管理员`、`Reason=原申请原因`、`Remark="无需人工审核，系统自动通过"`。
- 写一条批量成功审计：`DEAL/DEAL_CLOSE_AUTO_CONFIRM/DEAL`，`ActorType=PlatformAdmin`，摘要「人工审核未启用，一键自动确认解除 {n} 条待审核成交。」；返回 `{ confirmedCount }`。
- 开关关闭期间逐条人工确认 / 拒绝入口保留；并发与逐条审核由行锁与业务状态校验互斥。

## 3. 开关状态查询与后台列表扩展

- `GET /api/deals/close-review/toggle`（`DEAL_MANAGE`）：返回 `{ manualAuditEnabled, pendingCount }`；`pendingCount` 为当前 `DealStatus=CancellationPending` 的成交数量；无权限 403 并写失败审计。
- `GET /api/admin/deals` 列表项新增：`closeRequestedByUserId`、`closeRequestedByNickname`（左连接 `Users`）、`closeRequestedAt`、`closeRequestReason`；`FreightDeals` 无解除申请时均为 `null`。排序白名单与分页参数不变。

## 4. 前端页面与开关控制区

### 4.1 `DealCloseAuditPanel.vue`（「审核管理」页「成交解除审核」页签）

- 页签仅对具备 `DEAL_MANAGE` 权限的账号可见（由 `AdminAuditView.vue` 按 `canDealManage` 控制）；无权限账号不渲染页签，组件不挂载、不发起列表或开关请求。
- 数据：调用既有 `GET /api/admin/deals` 并固定 `dealStatus=2`（解除待确认），同时调用 `GET /api/deals/close-review/toggle` 取开关状态。
- 筛选：关键字（成交编号 / 货源编号或标题 / 货主 / 司机 / 车牌）；重置恢复关键字为空、排序 `id desc` 与第 1 页。
- 表格列：ID、成交编号、货源、货主、司机、车辆、成交金额、状态（解除待确认）、申请解除（申请人昵称与用户 ID、申请时间、原因）、成交时间、操作（固定右侧：「确认解除」「拒绝解除」）。
- 操作弹窗：展示订单摘要与申请原因；原因必填（≤500 字符）、备注可选；确认解除调用 `POST /api/deals/{dealId}/close-confirm`，拒绝解除调用 `POST /api/deals/{dealId}/close-reject`；成功后提示并刷新列表，失败由统一请求层提示并刷新。
- 开关提示条：
  - `manualAuditEnabled=false`：提示「成交解除无需人工审核：用户申请解除后系统将自动确认解除…」，`total > 0` 时展示「一键自动确认全部待审核（{total}）」按钮（二次确认后调用 `POST /api/deals/close-review/auto-confirm-pending`，成功提示数量或「当前没有待审核的解除申请」，随后刷新列表与开关状态）；
  - `manualAuditEnabled=true`：提示「成交解除需人工审核：用户申请解除后进入本页签，由具备 DEAL_MANAGE 权限的管理员确认解除或拒绝解除。」
- 排序：ID、成交编号、成交金额、状态、成交时间支持服务端排序；分页 10/20/50/100，空页回退。

### 4.2 后台「审核管理」页审核开关控制区（`AdminAuditView.vue`）

- 在既有「审核开关」控制区新增「成交解除人工审核」开关（`DEAL_CLOSE_MANUAL_AUDIT_ENABLED`），与既有四个开关一致：仅 `SYSTEM_CONFIG_MANAGE` 可见，通过既有系统配置接口（关键字 `MANUAL_AUDIT_ENABLED` 查询、存在则 `PUT` 携带 `rowVersion`、不存在则 `POST` 分组 `AUDIT`）读写，成功后刷新；系统配置页为等价入口。

### 4.3 路由、菜单与入口（2027-01-01 承载位置调整）

- 解除审核不再设独立页面 `/admin/deal-reviews`：`router/index.ts`、`AdminLayout.vue` 菜单与 `activeMenu`、`AdminIndexView.vue` 入口中的独立条目已移除，`AdminDealReviewsView.vue` 已删除；
- `AdminAuditView.vue` 新增「成交解除审核」页签（`canDealManage` 控制）并挂载 `DealCloseAuditPanel.vue`（懒渲染，切换页签时才加载数据）；
- `AdminLayout.vue` 的 `canViewAudits` 与 `AdminIndexView.vue` 的 `/admin/audits` 入口纳入 `DEAL_MANAGE`，确保仅有成交管理权限的账号仍可进入「审核管理」页使用解除审核页签。

## 5. 测试与兼容策略

- 既有成交测试（申请解除后断言「解除待确认」、确认/拒绝/取消待确认、并发申请、RBAC 成交处置、审计两张行）通过测试辅助方法 `EnableDealCloseManualAuditAsync` 显式开启人工审核开关适配默认自动确认。
- 新增 `DealCloseReviewToggleTests`：默认自动确认（历史、字段、审计、货源保持已成交）、司机申请自动确认、开关开启保持待审核、开关状态与待审核数量及普通用户 403、一键自动确认（仅处理待确认、历史/审计/返回数量/重复执行返回 0）、开关开启一键 400 与无权限 403 及失败审计。
- `AdminQueryServiceTests` 新增解除申请字段断言（待确认为申请人昵称/时间/原因，生效中为空）。

## 6. 取舍与边界

- 默认关闭 = 自动确认解除，与既有四类审核开关一致；需要人工把关解除申请的环境必须显式开启开关。
- 自动确认时历史以两条记录呈现（申请 + 系统确认），区别于审核面板类自动通过仅写一条记录，原因是「申请解除」本身是用户发起的显式业务动作，必须留痕。
- 一键自动确认与逐条人工审核并存，二者由行锁与状态校验互斥；不引入定时任务。
- 不修改数据库结构，无新迁移；不新增权限码；新审计动作仅新增常量。
