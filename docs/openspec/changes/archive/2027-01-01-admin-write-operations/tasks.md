# 任务清单：后台管理员写操作（用户禁用恢复、代注销与订单取消/解除处置）

> 勾选状态与真实执行结果一致。

## 1. 后端

- [x] 1.1 `AuditLogCodes.Actions` 新增 `UserStatusChange = "USER_STATUS_CHANGE"`（摘要覆盖禁用、恢复正常与代注销）。
- [x] 1.2 Application 新增 `IAdminUserService`（`ChangeUserStatusAsync`）。
- [x] 1.3 Infrastructure 新增 `AdminUserService`：`RBAC_MANAGE` 判定与失败审计、支持禁用（2）/恢复正常（1）/代用户注销（3）、已注销不可变更、禁止禁用与注销当前登录账户、同状态幂等、`RowVersion` 并发、禁用与注销撤销会话、代注销保留登录身份、成功审计。
- [x] 1.4 `AdminUserListItemDto` 增加 `RowVersion`，`AdminQueryService` 用户列表返回该字段。
- [x] 1.5 `AdminController` 新增 `PUT api/admin/users/{userId}/status`；`Program.cs` 注册 `IAdminUserService`。
- [x] 1.6 订单写操作复用既有 `api/deals/{dealId}/cancel|close-confirm|close-reject`，不新增接口、不改状态机。
- [x] 1.7 无数据库结构变更、无新迁移。

## 2. 测试

- [x] 2.1 新增 `AdminUserServiceTests` 7 项：禁用/恢复正常（审计、会话撤销、幂等）；代注销（会话撤销、登录身份保留、审计、重复注销与恢复被拒）；禁用后注销（允许、审计两条）；无权限拒绝与失败审计（含禁用管理员）；已注销/自禁用/自注销/不存在；参数校验；并发冲突。
- [x] 2.2 订单管理写操作状态流转与审计由既有 `FreightDealServiceTests`、`DealAuditTests` 覆盖。

## 3. 前端

- [x] 3.1 `types/models.ts` 用户列表项增加 `rowVersion`；`api/index.ts` 新增 `changeUserStatusApi`。
- [x] 3.2 `AdminUsersView.vue` 操作列：禁用 / 恢复正常 / 注销（二次确认 + `rowVersion`），当前登录账户禁用与注销按钮不可用，已注销不可变更。
- [x] 3.3 `AdminDealsView.vue` 操作列与弹窗：取消成交 / 确认解除 / 拒绝解除（原因必填、备注可选、≤500 字符），成功后刷新列表。

## 4. 验证

- [x] 4.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告（20.31s）。
- [x] 4.2 单元测试 134 / 134 通过。
- [x] 4.3 集成测试全量通过（328 / 328，含 `AdminUserServiceTests` 7 项，耗时 20m22s）。
- [x] 4.4 前端 `npx vue-tsc --noEmit` 0 错误；`npm run build` 成功（11.04s）。
- [x] 4.5 `openspec validate --all --strict` 通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
- [x] 4.6 容器重建并端到端验证：用户禁用后令牌 401 与登录 400、恢复后可登录；代注销 204 → 既有令牌 401、刷新失败、登录 400、原身份再次注册 400、已注销恢复/再注销 400、自注销 400、普通用户 403、审计 `USER_STATUS_CHANGE` 含注销摘要；订单写接口未认证 401、普通用户 403、管理员空原因 400 / 不存在成交 404。
- [x] 4.7 变更归档：`openspec archive admin-write-operations`（delta 已并入基线 `specs/account-and-access/spec.md` 与新建 `specs/frontend-admin/spec.md`，变更移入 `changes/archive/`）。

## 5. 文档

- [x] 5.1 新增 OpenSpec 变更 `admin-write-operations`（proposal / design / tasks / account-and-access 与 frontend-admin 两份 spec delta）。
- [x] 5.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 6. 遗留

- 用户状态更新时间沿用 `Users.UpdatedAt`；恢复用户不恢复原会话，需重新登录；代注销不可逆，不级联处置司机档案。
- 角色分配界面、批量操作与操作历史页面由后续迭代补充；订单写操作并发冲突提示由接口拦截器展示。
