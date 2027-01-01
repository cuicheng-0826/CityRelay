# 变更提案：成交解除审核页签与人工审核开关

## 1. 变更背景

成交解除审核（确认解除 / 拒绝解除）当前仅由后台「订单管理」页（`/admin/deals`）操作列承载，待审核记录与生效中、已结束成交混排；此前文档已标注「成交解除审核是否另设独立页面待确认」。同时，司机档案、司机证件、车辆资料、车辆证件四类审核均已提供可配置的人工审核开关（`*_MANUAL_AUDIT_ENABLED`，**默认关闭 = 自动通过**，支持查询开关状态与一键自动处理存量待审核数据），成交解除审核尚无同类开关。

经确认，本轮同时完成：

1. 后台新增「成交解除审核」承载位置：在「审核管理」页（`/admin/audits`）内新增「成交解除审核」页签（要求 `DEAL_MANAGE`），聚焦展示状态为「解除待确认」的成交并提供「确认解除」「拒绝解除」。
2. 为成交解除审核增加开关 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`，**默认关闭 = 自动确认解除**），沿用既有审核开关语义，并提供开关查询与一键自动确认存量待审核解除申请。

> 承载位置说明（2027-01-01）：解除审核最初按独立页面 `/admin/deal-reviews` 实现，同日按产品确认调整为「审核管理」页内页签，独立页面、菜单与入口已移除；后端接口、开关与数据模型不受影响。

## 2. 变更目标

1. 新增系统配置键 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`）：
   - `true`（且启用）：用户申请解除后成交进入「解除待确认」，由后台在「审核管理」页「成交解除审核」页签人工确认或拒绝（既有流程）。
   - `false` 或未配置（**默认**）：申请解除时在同一事务内自动确认解除（成交直接变为「已取消」），历史保留「申请解除」（申请人）与「确认解除」（系统自动、固定备注「无需人工审核，系统自动通过」）两条记录，并写入申请与系统自动确认两条审计。
2. 后台订单列表接口 `GET /api/admin/deals` 列表项新增当前解除申请字段：`closeRequestedByUserId`、`closeRequestedByNickname`、`closeRequestedAt`、`closeRequestReason`，供解除审核页签展示申请人、申请时间与原因。
3. 新增 `GET /api/deals/close-review/toggle`（`DEAL_MANAGE`）返回 `{ manualAuditEnabled, pendingCount }`；新增 `POST /api/deals/close-review/auto-confirm-pending`（`DEAL_MANAGE`，仅开关关闭时允许）一键自动确认全部解除待确认成交，返回 `{ confirmedCount }` 并写 `DEAL_CLOSE_AUTO_CONFIRM` 审计。
4. 前端在「审核管理」页新增「成交解除审核」页签（`DealCloseAuditPanel.vue`，要求 `DEAL_MANAGE`，无权限账号不展示页签且不发起请求）：仅展示解除待确认成交、关键字筛选、服务端排序与分页、确认解除 / 拒绝解除弹窗（原因必填）、开关关闭时提示条与「一键自动确认全部待审核」按钮。后台「审核开关」控制区新增「成交解除人工审核」开关。
5. 不新增权限码（复用 `DEAL_MANAGE` 与 `SYSTEM_CONFIG_MANAGE`）、不修改数据库结构、无新迁移。

## 3. 范围

### 3.1 包含

- 后端：
  - `SystemConfigurationReader` 新增 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 读取（缺省/禁用/取值非法按关闭处理）。
  - `FreightDealService.RequestCloseAsync` 增加开关判断与默认自动确认分支（状态、字段、两条历史、两条审计同事务）。
  - `IFreightDealService` / `FreightDealService` 新增 `GetCloseReviewToggleStateAsync`、`AutoConfirmPendingCloseAsync`；`AuditLogCodes` 新增 `DEAL_CLOSE_AUTO_CONFIRM`。
  - `DealController` 新增 `GET api/deals/close-review/toggle` 与 `POST api/deals/close-review/auto-confirm-pending`。
  - `AdminDealListItemDto` / `AdminQueryService.GetDealsPageAsync` 返回当前解除申请字段（含申请人昵称左连接）。
  - 集成测试：新增 `DealCloseReviewToggleTests` 6 项；适配既有依赖待审核流程的成交测试（显式开启人工审核开关）；`AdminQueryServiceTests` 新增解除申请字段断言。
- 前端：
  - `types/models.ts` 扩展 `AdminDealListItemDto`，新增 `DealCloseAuditToggleStateDto`、`AutoConfirmPendingDealsResultDto`；`api/index.ts` 新增 `getDealCloseReviewToggleApi`、`autoConfirmPendingDealCloseApi`。
  - 新增 `views/admin/DealCloseAuditPanel.vue` 并在 `AdminAuditView.vue` 接入「成交解除审核」页签（`DEAL_MANAGE`）；`AdminLayout.vue` 的 `canViewAudits` 与 `AdminIndexView.vue` 的 `/admin/audits` 入口纳入 `DEAL_MANAGE`。
  - `AdminAuditView.vue` 审核开关控制区新增第五个开关「成交解除人工审核」。
- 文档：新增 OpenSpec 变更 `deal-close-review-page-toggle`；同步 README、AI 交接文档、已知限制文档与项目日志。

### 3.2 不包含

- 不新增成交状态或审核状态枚举；不改变解除后的货源状态规则（保持已成交，不自动重新开放）。
- 不引入配置缓存与定时任务；存量待审核采用显式一键自动确认。
- 不新增权限码、不修改现有角色默认权限映射、不修改数据库结构与建库脚本、无新迁移。
- 不删除订单管理页既有取消成交 / 确认解除 / 拒绝解除入口（继续保留）。

## 4. 影响

- **行为变化**：开关默认关闭，用户申请解除后成交将由原先的「解除待确认」改为直接「已取消」；需要人工审核解除的环境必须显式创建 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED=true` 并启用。
- 后台侧边栏不新增独立入口；「审核管理」页由车辆/司机/证件页签扩展为含「成交解除审核」页签（`DEAL_MANAGE`），审核开关控制区由四个开关扩展为五个。
- 后台订单列表响应新增 4 个字段（均为既有成交字段的投影，不涉及敏感信息）。
