## ADDED Requirements

### Requirement: REQ-ADMIN-FE-009 后台用户、司机与订单列表页面

前端 MUST 在后台独立布局 `AdminLayout` 下提供三个列表页面，并按权限码展示菜单与页面：

- `/admin/users` 用户管理（`RBAC_MANAGE`）；
- `/admin/drivers` 司机管理（`DRIVER_AUDIT`）；
- `/admin/deals` 订单管理（`DEAL_MANAGE`）。

三个页面 MUST 统一提供：关键字搜索、条件筛选（用户状态 / 司机当前状态与审核状态 / 成交状态）、分页（10/20/50/100，显示总数）与服务端排序（点击列头切换升序/降序，取消排序恢复默认按 ID 倒序）。无权限时页面 MUST 展示权限提示且 MUST NOT 发起查询请求。司机管理页 MUST 展示当前状态与状态更新时间，并 MUST 为「正常」档案提供「禁用」、为「禁用」档案提供「恢复正常」操作，操作前 MUST 二次确认，提交时 MUST 携带 `rowVersion`，成功后 MUST 刷新列表；已注销档案 MUST NOT 提供状态变更操作。

#### Scenario: 管理员进入后台看到全部三个列表入口

- **GIVEN** 管理员持有 `PLATFORM_ADMIN` 角色（含全部权限码）
- **WHEN** 进入后台布局
- **THEN** 侧边栏显示「用户管理」「司机管理」「订单管理」入口

#### Scenario: 审核员仅看到具备权限的列表入口

- **GIVEN** 审核员持有 `PLATFORM_AUDITOR` 角色（含 `DRIVER_AUDIT`、`DEAL_MANAGE`，不含 `RBAC_MANAGE`）
- **WHEN** 查看后台侧边栏
- **THEN** 显示「司机管理」「订单管理」入口
- **AND** 不显示「用户管理」入口

#### Scenario: 用户列表搜索、筛选与排序

- **GIVEN** 管理员位于 `/admin/users`
- **WHEN** 输入关键字或选择账户状态并点击查询
- **THEN** 前端调用 `GET /api/admin/users` 并携带对应参数，分页重置到第 1 页
- **WHEN** 点击「注册时间」列头
- **THEN** 以 `sortBy=createdAt` 与对应 `sortOrder` 重新加载列表

#### Scenario: 司机列表展示状态并执行状态变更

- **GIVEN** 管理员位于 `/admin/drivers`，列表中存在状态为正常的司机档案
- **WHEN** 查看表格
- **THEN** 每行展示当前状态、审核状态与状态更新时间
- **WHEN** 点击「禁用」并确认
- **THEN** 前端调用 `PUT /api/drivers/{driverId}/platform-status?targetStatus=2&rowVersion=...`
- **AND** 成功后刷新列表，该行状态变为禁用并出现「恢复正常」操作
- **AND** 已注销档案仅显示「不可变更」

#### Scenario: 订单列表展示关键字段并筛选

- **GIVEN** 管理员或审核员位于 `/admin/deals`
- **WHEN** 页面加载完成
- **THEN** 表格展示成交编号、货源、货主、司机、车辆、成交金额、状态、成交时间与创建时间
- **WHEN** 选择成交状态并查询或点击金额列头排序
- **THEN** 前端以对应 `dealStatus`、`sortBy=dealAmount`、`sortOrder` 重新加载分页数据

#### Scenario: 无权限访问列表页面

- **GIVEN** 当前账号不具备某列表页面所需权限码
- **WHEN** 访问该后台页面
- **THEN** 页面展示缺少对应权限的提示
- **AND** 不发起列表查询请求
