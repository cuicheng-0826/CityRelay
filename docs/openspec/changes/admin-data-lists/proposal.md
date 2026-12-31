# 变更提案：后台全部用户、司机与订单列表页面

## 1. 变更背景

后台独立布局（`AdminLayout`）目前只提供审核管理、角色权限、系统配置、审计日志四个模块，缺少对平台全量业务数据的只读总览：

1. 无法查看全部用户及其账户状态、登录身份（脱敏）与后台角色。
2. 无法查看全部司机档案与司机状态；平台侧司机禁用/恢复正常仅存在于审核面板的待审核列表，已处理或未提交档案无法从后台定位与处置。
3. 无法查看全部订单（撮合成交记录）及其货主、司机、车辆、金额与状态。

## 2. 变更目标

1. 新增后端后台数据列表只读接口：`GET /api/admin/users`、`GET /api/admin/drivers`、`GET /api/admin/deals`，均支持分页、关键字搜索、状态筛选与基础排序，并沿用现有模块权限码判定（`RBAC_MANAGE` / `DRIVER_AUDIT` / `DEAL_MANAGE`）。
2. 司机列表展示当前状态与状态更新时间（`Drivers.UpdatedAt`），并复用既有平台侧状态变更接口 `PUT /api/drivers/{driverId}/platform-status` 完成禁用与恢复正常。
3. 新增后台页面 `/admin/users`（用户管理）、`/admin/drivers`（司机管理）、`/admin/deals`（订单管理），统一提供筛选区、可排序表格、分页与清晰的页面结构。
4. 不新增权限码、不修改数据库结构、不改变既有接口与业务规则。

## 3. 范围

### 3.1 包含

- 后端：
  - Application：`IAdminQueryService`、`AdminQueryModels`（用户/司机/订单查询请求与分页 DTO）。
  - Infrastructure：`AdminQueryService`（权限判定 + 失败审计、分页、搜索、筛选、排序白名单、用户登录身份解密脱敏与完整值 HMAC 精确检索）。
  - WebApi：`AdminController`（`GET api/admin/users`、`GET api/admin/drivers`、`GET api/admin/deals`）；`Program.cs` 注册服务。
  - 测试：`AdminQueryServiceTests` 9 项集成测试。
- 前端：
  - `types/models.ts`、`api/index.ts` 增加后台列表 DTO 与三个查询接口。
  - 新增 `views/admin/AdminUsersView.vue`、`AdminDriversView.vue`、`AdminDealsView.vue`。
  - `AdminLayout.vue` 菜单增加用户管理、司机管理、订单管理（按权限码显示）；`AdminIndexView.vue` 入口与 `router/index.ts` 路由增加三个 `/admin/**` 页面。
- 文档：OpenSpec 变更 `admin-data-lists`；同步 README、AI 交接文档、已知限制文档与项目日志。

### 3.2 不包含

- 数据库结构、EF 模型快照与 Migration 变更；不新增 `DriverStatusUpdatedAt` 专用列（状态更新时间沿用 `Drivers.UpdatedAt`，状态变更、资料修改与审核操作均会刷新）。
- 后端写操作（用户禁用/注销、订单取消/解除确认等）：本次仅提供列表查询；司机状态变更复用既有平台侧接口；订单处置仍沿用既有 `api/deals/**` 接口。
- 新增独立权限码：用户列表沿用 `RBAC_MANAGE`，司机列表与状态变更沿用 `DRIVER_AUDIT`，订单列表沿用 `DEAL_MANAGE`，避免既有角色权限映射需要回填。
- 前端单元测试 / E2E 工具链。

## 4. 影响

- 后端新增 3 个只读接口与 1 个服务，无数据库结构变化，既有角色默认权限映射不变。
- 后台侧边栏新增「用户管理」「司机管理」「订单管理」入口，管理员在 `/admin` 默认进入用户管理（首个可访问入口）。
- 司机列表权限为 `DRIVER_AUDIT`：平台管理员与平台审核员均可见并执行状态处置；用户列表仅平台管理员（`RBAC_MANAGE`）；订单列表平台管理员与平台审核员均可见（`DEAL_MANAGE`）。
- 一期「订单」严格对应撮合成交记录（`FreightDeals`），不代表运输订单或运输履约。
