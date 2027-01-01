# tasks: deal-close-review-page-toggle

## 1. 后端

- [x] 1.1 `SystemConfigurationReader` 新增 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 读取（缺省/禁用/取值非法按关闭=自动确认解除处理）
- [x] 1.2 `AuditLogCodes.Actions` 新增 `DEAL_CLOSE_AUTO_CONFIRM`
- [x] 1.3 `FreightDealService` 注入 `SystemConfigurationReader`；`RequestCloseAsync` 开关关闭时同事务自动确认解除（直接已取消、两条历史：申请 + 系统确认、两条审计：申请 + 系统自动确认）；开关开启时保持待审核流程
- [x] 1.4 `IFreightDealService` / `FreightDealService` 新增 `GetCloseReviewToggleStateAsync`、`AutoConfirmPendingCloseAsync`（`DEAL_MANAGE`、开关开启一键 400、批量确认并写 `DEAL_CLOSE_AUTO_CONFIRM` 审计）；`DealModels` 新增 `DealCloseAuditToggleStateDto`、`AutoConfirmPendingDealsResultDto`
- [x] 1.5 `DealController` 新增 `GET api/deals/close-review/toggle` 与 `POST api/deals/close-review/auto-confirm-pending`
- [x] 1.6 `AdminDealListItemDto` 新增解除申请字段（申请人 ID/昵称、申请时间、申请原因），`AdminQueryService.GetDealsPageAsync` 左连接申请人用户并投影

## 2. 前端

- [x] 2.1 `types/models.ts` 扩展 `AdminDealListItemDto`，新增 `DealCloseAuditToggleStateDto`、`AutoConfirmPendingDealsResultDto`；`api/index.ts` 新增 `getDealCloseReviewToggleApi`、`autoConfirmPendingDealCloseApi`
- [x] 2.2 新增 `views/admin/DealCloseAuditPanel.vue`（审核管理页「成交解除审核」页签：解除待确认列表、关键字筛选、服务端排序分页、确认解除 / 拒绝解除弹窗、开关提示条与一键自动确认全部待审核）
- [x] 2.3 `AdminAuditView.vue` 接入页签（`DEAL_MANAGE`，懒渲染）；`AdminLayout.vue` 的 `canViewAudits` 与 `AdminIndexView.vue` 的 `/admin/audits` 入口纳入 `DEAL_MANAGE`（2027-01-01 调整：独立页面 `/admin/deal-reviews` 及其路由、菜单、入口已移除，`AdminDealReviewsView.vue` 已删除）
- [x] 2.4 `AdminAuditView.vue` 「审核开关」控制区新增成交解除人工审核开关（`DEAL_CLOSE_MANUAL_AUDIT_ENABLED`）
- [x] 2.5 `vue-tsc` 0 错误、`npm run build` 成功（页签调整后复跑亦通过）
- [x] 2.6 承载位置调整（2027-01-01）：解除审核由独立页面 `/admin/deal-reviews` 迁移为「审核管理」页「成交解除审核」页签（`DealCloseAuditPanel.vue`），独立路由、菜单、入口与 `AdminDealReviewsView.vue` 移除

## 3. 测试与验证

- [x] 3.1 集成测试：新增 `DealCloseReviewToggleTests` 6 项；适配既有成交测试显式开启人工审核开关；`AdminQueryServiceTests` 新增解除申请字段断言
- [x] 3.2 定向集成测试通过（成交 / 后台查询 / RBAC 权限，59/59，4m43s）
- [x] 3.3 全量集成测试复跑通过（405/405，0 失败 0 跳过，24m47s）；单元测试 134/134；`dotnet build CityRelay.sln` 0 错误 0 警告
- [x] 3.4 容器重建与端到端验证（96 项断言通过：默认自动确认、开关开启进入待审核、解除审核列表字段与筛选、确认解除/拒绝解除、一键自动确认、开关开启一键 400、权限 401/403、审计、SPA 与构建产物、审核开关控制区第五个开关；验证时解除审核为独立页面承载，后端接口与交互语义在页签承载下不变）
- [x] 3.5 `openspec validate --all --strict` 通过（36/36）

## 4. 文档

- [x] 4.1 新增 OpenSpec 变更 `deal-close-review-page-toggle`（proposal / design / tasks / `REQ-DEAL-014/015`、`REQ-INFRA-025`、`REQ-ADMIN-FE-018`）
- [x] 4.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
