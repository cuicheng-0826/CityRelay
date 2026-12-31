# 变更提案：后台管理员写操作（用户禁用恢复、代注销与订单取消/解除处置）

## 1. 变更背景

`admin-data-lists` 已补齐后台用户、司机与订单三个列表页面，但写操作不完整：

1. 用户管理页仅能查看，缺少禁用、恢复正常与代用户注销账户（前端与后端均无对应接口）；用户本人注销仅有 `POST api/users/me/deactivate`，后台无法处置违规或废弃账户。
2. 订单管理页仅能查看，缺少取消成交、确认解除、拒绝解除入口；后端既有 `POST /api/deals/{dealId}/cancel`、`close-confirm`、`close-reject`（均要求 `DEAL_MANAGE`）未在后台页面接入。
3. 司机管理页的禁用/恢复正常已在 `admin-data-lists` 中接入既有 `PUT /api/drivers/{driverId}/platform-status`，本次无需改动。

## 2. 变更目标

1. 后端新增后台用户账户状态变更接口 `PUT /api/admin/users/{userId}/status`，支持禁用（`targetStatus=2`）、恢复正常（`1`）与代用户注销（`3`），要求 `RBAC_MANAGE`，写失败/成功审计，禁止禁用或注销当前登录账户，已注销账户不可变更，`rowVersion` 并发控制；禁用与注销均撤销该用户全部未撤销会话；代注销沿用本人注销口径，保留登录身份绑定且不可逆。
2. 后台用户列表返回 `rowVersion`，供状态变更携带。
3. 前端用户管理页增加「禁用」/「恢复正常」/「注销」操作（二次确认、携带 `rowVersion`、当前登录账户的禁用与注销按钮不可用）。
4. 前端订单管理页增加「取消成交」「确认解除」「拒绝解除」操作（弹窗填写必填原因 + 可选备注，≤500 字符），复用既有 `api/deals/**` 接口。
5. 不新增权限码、不修改数据库结构、不新增迁移，不改变既有成交状态机与规则，不改变本人注销接口。

## 3. 范围

### 3.1 包含

- 后端：
  - `AuditLogCodes.Actions` 新增 `USER_STATUS_CHANGE`。
  - Application：`IAdminUserService`（`ChangeUserStatusAsync`）。
  - Infrastructure：`AdminUserService`（`RBAC_MANAGE` 判定 + 失败审计、状态校验、自禁用与自注销保护、幂等、`rowVersion` 并发、禁用/注销撤销会话、注销保留登录身份、成功审计）；`AdminQueryService` 用户列表返回 `RowVersion`。
  - WebApi：`AdminController` 新增 `PUT api/admin/users/{userId}/status?targetStatus=&rowVersion=`；`Program.cs` 注册 `IAdminUserService`。
  - 测试：`AdminUserServiceTests` 7 项集成测试。
- 前端：
  - `types/models.ts`：`AdminUserListItemDto` 增加 `rowVersion`。
  - `api/index.ts`：新增 `changeUserStatusApi`。
  - `AdminUsersView.vue`：操作列（禁用 / 恢复正常 / 注销 / 不可变更），当前登录账户的禁用与注销按钮不可用。
  - `AdminDealsView.vue`：操作列（取消成交 / 确认解除 / 拒绝解除）与原因/备注弹窗。
- 文档：OpenSpec 变更 `admin-write-operations`（完成后归档）；同步 README、AI 交接文档、已知限制文档与项目日志。

### 3.2 不包含

- 数据库结构、EF 模型快照与 Migration 变更。
- 用户本人注销接口 `POST api/users/me/deactivate` 的改动。
- 注销后恢复账户（注销不可逆）、注销时的司机档案级联处置（由司机管理页独立处置）。
- 用户角色分配/撤销界面、后台新增文件管理或系统配置页面。
- 司机管理页写操作（已在上轮完成）。
- 后续可选的批量操作、操作历史查询页面。

## 4. 影响

- 后端新增 1 个写接口与 1 个服务；用户列表 DTO 增加 `rowVersion` 字段（向后兼容的响应扩展）。
- 用户被禁用后：已签发访问令牌立即被账户状态校验中间件拦截（401「账户已被禁用或注销。」），刷新令牌失败，重新登录返回 400「当前账户已被禁用或注销，无法登录。」；恢复正常后需重新登录。
- 用户被代注销后：账户状态变为已注销且不可恢复，既有访问令牌立即返回 401，刷新令牌失败，重新登录返回 400；原登录身份已绑定，无法再次注册（400「该登录身份已存在，不能重复注册。」）。
- 订单管理页写操作完全复用 `api/deals/{dealId}/cancel|close-confirm|close-reject`，成交状态机不变（生效中 → 已关闭；解除待确认 → 已取消/生效中/已关闭）。
- 审计：用户状态变更（禁用、恢复、注销）写 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计；无权限写 `RBAC` / `ACCESS_DENIED` / `USER` 失败审计。
