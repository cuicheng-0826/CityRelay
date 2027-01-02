# 设计说明：后台全部用户、司机与订单列表

## 1. 分层与组件

| 层 | 组件 | 职责 |
| --- | --- | --- |
| Application | `IAdminQueryService` | 后台用户/司机/订单列表查询契约（3 个只读方法） |
| Application | `AdminQueryModels` | 查询请求（分页、关键字、筛选、排序）与分页响应 DTO |
| Infrastructure | `AdminQueryService` | 权限判定与失败审计、查询组合、分页计数、排序白名单、身份脱敏 |
| WebApi | `AdminController` | `api/admin/users`、`api/admin/drivers`、`api/admin/deals` |
| WebApi | `DriverController`（既有） | `PUT api/drivers/{driverId}/platform-status` 供司机列表执行禁用/恢复正常 |
| Frontend | `AdminUsersView.vue` / `AdminDriversView.vue` / `AdminDealsView.vue` | 后台列表页面 |
| Frontend | `AdminLayout.vue` / `AdminIndexView.vue` / `router/index.ts` | 后台菜单、默认入口与路由 |

## 2. 接口契约

### 2.1 `GET /api/admin/users`

- 权限：账户正常且持有 `RBAC_MANAGE`；拒绝时写失败审计（`ModuleCode=RBAC`、`ActionCode=ACCESS_DENIED`、`ResourceType=USER`、`ActionResult=Failure`）并返回 403「无权查询后台用户列表。」。
- 查询参数：`pageNumber`（默认 1，≥1）、`pageSize`（默认 20，1–100）、`keyword`（≤100 字符）、`userStatus`、`sortBy`、`sortOrder`。
- 搜索：`keyword` 匹配 `UserNo` 或 `Nickname` 包含，或按完整身份值计算 HMAC-SHA256 与 `UserIdentities.IdentityValueHash` 精确匹配（不完整手机号片段不命中）。
- 排序字段：`id`、`userNo`、`nickname`、`userStatus`、`createdAt`、`lastLoginAt`、`updatedAt`；默认 `id desc`；`sortOrder` 仅接受 `asc`/`desc`。
- 返回项字段：`id`、`userNo`、`nickname`、`userStatus`、`identities[]`（`providerCode`、`providerAppScope`、`maskedValue`、`isVerified`）、`roleCodes[]`、`createdAt`、`lastLoginAt`、`updatedAt`。
- 脱敏规则：`PHONE` 保留前 3 位与后 4 位（如 `139****3233`）；邮箱保留本地部分首字符与完整域名（如 `a***@example.com`）；其他值保留首尾各 1 位；不返回明文、密文或摘要。

### 2.2 `GET /api/admin/drivers`

- 权限：账户正常且持有 `DRIVER_AUDIT`；拒绝写失败审计（`ModuleCode=DRIVER`、`ActionCode=ACCESS_DENIED`、`ResourceType=DRIVER`）并返回 403「无权查询后台司机列表。」。
- 查询参数：`pageNumber`、`pageSize`、`keyword`（司机编号、司机姓名、所属用户编号、所属用户昵称）、`driverStatus`、`auditStatus`、`sortBy`、`sortOrder`。
- 排序字段：`id`、`driverNo`、`driverName`、`driverStatus`、`auditStatus`、`updatedAt`、`createdAt`；默认 `id desc`。
- 返回全部档案（含已注销历史档案），字段：`id`、`driverNo`、`userId`、`userNo`、`userNickname`、`driverName`、`driverStatus`、`auditStatus`、`lastAuditRemark`、`lastAuditedAt`、`updatedAt`（视为状态更新时间）、`createdAt`、`rowVersion`。
- 状态变更：复用 `PUT api/drivers/{driverId}/platform-status?targetStatus=&rowVersion=`，仅支持 `Disabled(2)` 与 `Normal(1)`；已注销档案不可变更；状态相同直接返回；成功写 `DRIVER_STATUS_CHANGE` 审计。

### 2.3 `GET /api/admin/deals`

- 权限：账户正常且持有 `DEAL_MANAGE`；拒绝写失败审计（`ModuleCode=DEAL`、`ActionCode=ACCESS_DENIED`、`ResourceType=FREIGHT_DEAL`）并返回 403「无权查询后台订单列表。」。
- 查询参数：`pageNumber`、`pageSize`、`keyword`（成交编号、货源编号、货源标题快照、货物名称快照、车牌快照、货主昵称、司机姓名）、`dealStatus`、`sortBy`、`sortOrder`。
- 排序字段：`id`、`dealNo`、`dealAmount`、`dealStatus`、`acceptedAt`、`createdAt`、`updatedAt`；默认 `id desc`。
- 返回字段：`id`、`dealNo`、`freightId`、`freightNo`、`freightTitleSnapshot`、`cargoNameSnapshot`、`publisherUserId`、`publisherNickname`、`driverId`、`driverUserId`、`driverName`、`vehicleId`、`vehiclePlateNumberSnapshot`、`vehicleTypeSnapshot`、`dealAmount`、`currencyCode`、`dealStatus`、`acceptedAt`、`closedAt`、`createdAt`、`updatedAt`。

### 2.4 公共校验

- 分页非法：`pageNumber < 1` 或 `pageSize` 超出 1–100 抛出 `ArgumentOutOfRangeException` → 400。
- 筛选枚举未定义：`ArgumentOutOfRangeException` → 400。
- 排序字段不在白名单或方向非 `asc`/`desc`：`ArgumentException` → 400（「不支持的排序字段。」/「排序方向只支持 asc 或 desc。」）。

## 3. 前端页面

- `AdminUsersView.vue`（`/admin/users`，需 `RBAC_MANAGE`）：关键字 + 账户状态筛选；表格列 ID、用户编号、昵称、登录身份（脱敏标签）、账户状态、后台角色（平台管理员/平台审核员）、注册时间、最近登录，均支持服务端排序；分页 10/20/50/100。
- `AdminDriversView.vue`（`/admin/drivers`，需 `DRIVER_AUDIT`）：关键字 + 当前状态 + 审核状态筛选；表格列 ID、司机编号、司机姓名、所属用户（昵称 + 用户 ID + 用户编号）、当前状态、审核状态、状态更新时间、创建时间、操作；正常→禁用、禁用→恢复正常（`ElMessageBox` 二次确认，提交 `rowVersion`，成功后刷新列表并同步新版本）；已注销显示「不可变更」。
- `AdminDealsView.vue`（`/admin/deals`，需 `DEAL_MANAGE`）：关键字 + 成交状态筛选；表格列 ID、成交编号、货源（标题 + 编号/ID + 货物）、货主、司机、车辆（车牌 + 车型）、成交金额、状态、成交时间、创建时间；金额/状态/时间列支持服务端排序。
- 无权限时页面展示权限提示且不发起查询请求；排序变更与筛选查询重置到第 1 页；删除末页最后一条后自动回退一页。

## 4. 权限码说明

不新增权限码，沿用既有 8 个模块级权限码的语义划分：

| 列表 | 权限码 | 默认可见角色 |
| --- | --- | --- |
| 全部用户 | `RBAC_MANAGE` | 平台管理员 |
| 全部司机 | `DRIVER_AUDIT` | 平台管理员、平台审核员 |
| 全部订单 | `DEAL_MANAGE` | 平台管理员、平台审核员 |

## 5. 已知边界

- 用户登录身份仅支持按完整值检索（密文存储、HMAC 精确匹配）；列表仅展示脱敏值。
- 状态更新时间沿用 `Drivers.UpdatedAt`，资料修改与审核操作同样刷新该时间，系统未新增独立状态时间列。
- 本次不提供用户状态变更、订单处置按钮（复用既有接口或后续迭代）。

## 6. 测试策略

- 集成测试 `AdminQueryServiceTests`（9 项）：
  - 用户列表：管理员可见关键字段/角色/脱敏身份；关键字（昵称与完整手机号 HMAC）与状态筛选；排序与参数校验；无权限拒绝并写失败审计、禁用操作人被拒绝。
  - 司机列表：全量含已注销、状态/审核状态筛选、关键字、分页；`updatedAt` 排序；审核员可访问、普通用户拒绝并写审计。
  - 订单列表：真实业务路径生成成交后字段核对、关键字/状态筛选、金额排序、分页、参数校验；审核员可访问、普通用户拒绝并写审计。
- 端到端（容器统一入口 `http://localhost:8080`）：管理员登录后三个列表 200、搜索筛选排序生效、司机禁用/恢复正常闭环、无权限 403、未认证 401。
