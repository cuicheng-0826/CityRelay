# 任务清单：后台全部用户、司机与订单列表页面

## 1. 后端

- [x] 1.1 Application 新增 `IAdminQueryService` 与 `AdminQueryModels`（用户/司机/订单查询请求与分页 DTO）。
- [x] 1.2 Infrastructure 新增 `AdminQueryService`：三步权限判定（`RBAC_MANAGE` / `DRIVER_AUDIT` / `DEAL_MANAGE`）、失败审计、分页、关键字搜索、状态筛选、排序白名单、用户身份解密脱敏与完整值 HMAC 精确检索。
- [x] 1.3 WebApi 新增 `AdminController`（`GET api/admin/users`、`GET api/admin/drivers`、`GET api/admin/deals`）；`Program.cs` 注册 `IAdminQueryService`。
- [x] 1.4 司机状态变更复用既有 `PUT api/drivers/{driverId}/platform-status`，不新增写接口；无数据库结构变更、无新迁移。
- [x] 1.5 集成测试 `AdminQueryServiceTests` 9 项：用户列表 4 项、司机列表 3 项、订单列表 2 项（含权限拒绝、筛选、搜索、排序、分页、参数校验）。

## 2. 前端

- [x] 2.1 `types/models.ts` 增加 `AdminUser*`、`AdminDriver*`、`AdminDeal*` 列表 DTO；`api/index.ts` 增加 `getAdminUsersApi`、`getAdminDriversApi`、`getAdminDealsApi`。
- [x] 2.2 新增 `views/admin/AdminUsersView.vue`：关键字（编号/昵称/完整手机号或邮箱）、账户状态筛选、脱敏身份与后台角色展示、服务端排序、分页。
- [x] 2.3 新增 `views/admin/AdminDriversView.vue`：关键字、当前状态与审核状态筛选、状态更新时间列、禁用/恢复正常（二次确认 + RowVersion）、已注销不可变更、服务端排序与分页。
- [x] 2.4 新增 `views/admin/AdminDealsView.vue`：关键字、成交状态筛选、货源/货主/司机/车辆/金额/状态/时间列、服务端排序与分页。
- [x] 2.5 `AdminLayout.vue` 菜单增加用户管理、司机管理、订单管理（按权限码显示）并补充 `activeMenu`；`AdminIndexView.vue` 增加三个入口；`router/index.ts` 增加 `/admin/users`、`/admin/drivers`、`/admin/deals` 路由。

## 3. 验证

- [x] 3.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 3.2 单元测试 134 / 134 通过。
- [x] 3.3 集成测试全量通过（321 / 321，含新增 9 项，耗时 19m46s，见验证记录）。
- [x] 3.4 前端 `npx vue-tsc --noEmit` 0 错误；`npm run build` 成功。
- [x] 3.5 `openspec validate --all --strict` 通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
- [x] 3.6 容器重建并端到端验证：管理员登录后三个列表 200、搜索/筛选/排序生效、司机禁用与恢复正常闭环、普通用户 403、未认证 401。

## 4. 文档

- [x] 4.1 新增 OpenSpec 变更 `admin-data-lists`（proposal / design / tasks / 四个能力 spec delta：REQ-AUTH-014、REQ-DV-029、REQ-DEAL-113、REQ-ADMIN-FE-009）。
- [x] 4.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 5. 遗留

- 状态更新时间沿用 `Drivers.UpdatedAt`（状态变更、资料修改与审核操作均刷新）；如需独立记录纯状态变更时间，需新增列并登记 R3.1 批准差异。
- 用户状态变更、订单取消/解除确认等后台写操作未在列表页提供，沿用既有接口或后续迭代。
- 本地开发库无成交记录，订单列表按数据有值路径由集成测试覆盖；端到端仅验证空列表与参数校验。
