# 设计：后台管理员写操作（用户禁用恢复、代注销与订单取消/解除处置）

## 1. 后端设计

### 1.1 用户账户状态变更

- 契约：`CityRelay.Application.Admin.IAdminUserService.ChangeUserStatusAsync(operatorUserId, targetUserId, targetStatus, rowVersion, ct)`。
- 实现：`CityRelay.Infrastructure.Services.Admin.AdminUserService`，依赖 `CityRelayDbContext` 与 `AuditLogWriter`（与 `AdminQueryService` 同模式）。
- 接口：`PUT /api/admin/users/{userId}/status?targetStatus={1|2|3}&rowVersion={base64}`，与司机 `PUT /api/drivers/{driverId}/platform-status` 参数风格一致；返回 204。
- 校验顺序：
  1. `targetStatus` 枚举合法（1 正常 / 2 禁用 / 3 已注销），非法枚举返回 400；
  2. `rowVersion` 非空，否则 400；
  3. 操作人存在且状态正常（否则 404「操作人不存在。」/ 400「操作人账户不可用。」）；
  4. 持有启用角色授予的 `RBAC_MANAGE` 权限，否则写 `ACCESS_DENIED` 失败审计并返回 403「无权变更用户账户状态。」；
  5. 目标用户存在（404「用户不存在。」）；
  6. 目标非已注销（400「已注销用户不能变更状态。」，注销不可逆、不幂等）；
  7. 不能禁用当前登录账户（400「不能禁用当前登录的账户。」），不能注销当前登录账户（400「不能注销当前登录的账户。」）；
  8. 目标状态与当前一致时幂等返回 204，不刷新 `UpdatedAt`、不写审计。
- 状态变更：以 `Users.RowVersion` 作为并发令牌（`OriginalValue = rowVersion`），写 `UserStatus`、`UpdatedAt = UtcNow`；目标状态为禁用或已注销时同时把该用户 `RevokedAt IS NULL` 的 `UserSessions` 全部置为 `RevokedAt = now`；追加成功审计 `RBAC` / `USER_STATUS_CHANGE` / `USER`（`ResourceId = UserNo`，`ActorType = PlatformAdmin`），摘要分别为「后台禁用用户账户 …」「后台注销用户账户 …」「后台恢复用户账户 … 为正常状态」。
- 代注销口径与本人注销一致：仅变更 `Users.UserStatus` 并撤销会话，不删除登录身份绑定（`UserIdentities` 保留），避免同一身份被再次注册为新账户；司机档案不级联处置，由司机管理页独立变更司机状态。
- 并发冲突：`DbUpdateConcurrencyException` 由 `CityRelayControllerBase` 映射为 409。
- 审计：权限拒绝记录 `ModuleCode = RBAC`、`ActionCode = ACCESS_DENIED`、`ResourceType = USER`、`ActionResult = Failure`、`ActorType = NormalUser`。
- 登录与令牌失效：既有 `AccountStatusMiddleware` 对已认证请求校验账户状态，禁用或注销后既有访问令牌立即返回 401「账户已被禁用或注销。」；`AuthService` 登录与刷新均校验 `UserStatus == Normal`，无需改动。

### 1.2 用户列表 DTO

- `AdminUserListItemDto` 增加 `RowVersion`（`byte[]`，JSON 序列化为 base64 字符串），`AdminQueryService` 查询投影补充 `x.RowVersion`。

### 1.3 订单写操作（复用既有实现）

- 沿用 `FreightDealService.CancelAsync` / `ConfirmCloseAsync` / `RejectCloseAsync` 与 `DealController` 的 `POST /api/deals/{dealId}/cancel|close-confirm|close-reject`；均要求 `DEAL_MANAGE`，必填原因（≤500）、可选备注（≤500），写成交历史与审计日志。
- 状态机不变（`FreightDealRules`）：生效中（1）可取消 → 已关闭（4）；解除待确认（2）可确认解除 → 已取消（3）、拒绝解除 → 生效中（1）、取消成交 → 已关闭（4）；已取消/已关闭为终态。
- 不新增后端接口。

## 2. 前端设计

### 2.1 用户管理页 `AdminUsersView.vue`

- 操作列：`userStatus == 1` 显示「禁用」（`warning`）与「注销」（`danger`），`userStatus == 2` 显示「恢复正常」（`primary`）与「注销」（`danger`），`userStatus == 3` 显示「不可变更」。
- 禁用、注销当前登录账户（`auth.user?.userId === row.id`）时对应按钮禁用并分别提示「不能禁用当前登录的账户」「不能注销当前登录的账户」。
- 点击后 `ElMessageBox.confirm` 二次确认（禁用提示令牌立即失效；恢复提示可重新登录；注销提示不可恢复、令牌立即失效且原登录身份不能再次注册），调用 `changeUserStatusApi(id, targetStatus, row.rowVersion)`，成功提示并刷新，失败也刷新以同步 `rowVersion`。

### 2.2 订单管理页 `AdminDealsView.vue`

- 操作列：生效中显示「取消成交」；解除待确认显示「确认解除」「拒绝解除」「取消成交」；终态显示「已终结」。
- 弹窗表单：原因（必填，≤500，显示字数）、备注（可选，≤500）；未填写原因时前端提示并阻止提交；提交中按钮 loading。
- 复用既有接口封装 `cancelDealApi` / `confirmDealCloseApi` / `rejectDealCloseApi`；成功关闭弹窗并刷新列表，失败刷新列表以同步最新状态。

## 3. 测试策略

- 新增 `AdminUserServiceTests` 7 项：禁用/恢复 + 会话撤销 + 审计 + 幂等；代注销（会话撤销、登录身份保留、审计、重复注销与恢复被拒）；禁用后注销（允许，审计两条）；无权限（审核员/普通用户/禁用管理员）与失败审计；已注销/自禁用/自注销/不存在；参数校验；并发冲突。
- 订单管理写操作状态流转与审计由既有 DB08 集成测试覆盖（`FreightDealServiceTests`、`DealAuditTests`）。
- 端到端：管理员用户禁用 → 被禁用用户令牌 401 / 登录 400 → 恢复登录成功；代注销 → 既有令牌 401 / 刷新失败 / 登录 400 → 原登录身份再次注册 400；自注销 400、已注销恢复 400；订单写接口未认证 401、普通用户 403、管理员不存在成交 404、空原因 400。

## 4. 风险与边界

- 用户状态变更未引入专用状态变更时间列，更新时间沿用 `Users.UpdatedAt`；如需独立记录需新增列并登记 R3.1 批准差异。
- 恢复用户后不恢复其原有会话（需重新登录）；代注销不可逆，界面已二次确认并在按钮上对当前登录账户禁用。
- 订单写操作依赖列表中的 `dealId` 与当前状态；并发状态下后到请求由服务端状态机拒绝并给出 400 提示，前端刷新列表。
- 用户列表响应增加 `rowVersion` 对既有调用方无破坏性影响。
