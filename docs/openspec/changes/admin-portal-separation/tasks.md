# 任务清单：后台管理独立登录与页面隔离

## 1. 后端

- [x] 1.1 `PlatformRoleAuthorization` 新增 `HasAnyPermissionAsync`（启用角色 + 启用权限的任一权限判定）。
- [x] 1.2 `IAuthService` / `AuthService` 新增 `AdminLoginAsync`，复用登录校验并增加后台权限门槛；无权限抛 `UnauthorizedAccessException`，不创建会话、不更新登录时间。
- [x] 1.3 `AuthController` 新增匿名接口 `POST /api/auth/admin/login`：成功 200、无后台权限 403、身份不存在或账户不可用 400。
- [x] 1.4 集成测试 `AdminLoginIntegrationTests`（5 项）：管理员与审核员成功、普通用户 403 且普通登录仍可用、未知身份 400、禁用账户 400、禁用角色拒绝、禁用权限拒绝。

## 2. 前端

- [x] 2.1 `api/index.ts` 新增 `adminLoginApi`（`POST /api/auth/admin/login`）。
- [x] 2.2 `stores/auth.ts` 新增 `adminLogin`、`hasAdminAccess`；登录态切换时重置权限码缓存。
- [x] 2.3 `http.ts`：`isAuthEndpoint` 增加后台登录端点；登录失效跳转在 `/admin` 路径下改为 `/admin/login`。
- [x] 2.4 新增 `views/admin/AdminLoginView.vue`：独立后台登录页，调用后台登录接口，支持 `forbidden` 提示与 `redirect` 跳转，无注册入口。
- [x] 2.5 新增 `layouts/AdminLayout.vue`：独立后台布局与按权限过滤的后台菜单，退出登录返回 `/admin/login`。
- [x] 2.6 路由：新增 `/admin/login` 与独立 `/admin` 布局路由组；普通端 `AppLayout` 移除全部 `/admin/**` 子路由。
- [x] 2.7 路由守卫：`/admin/**` 校验登录与后台权限，未登录或无权跳转 `/admin/login`；已登录管理员访问 `/admin/login` 进入 `/admin`。
- [x] 2.8 `AppLayout.vue` 移除后台管理菜单与 `loadPermissions` 调用。

## 3. 验证

- [x] 3.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 3.2 单元测试 130 / 130 通过。
- [x] 3.3 集成测试全量通过（含新增 5 项，见验证记录）。
- [x] 3.4 前端 `npx vue-tsc --noEmit` 0 错误；`npm run build` 成功。
- [x] 3.5 `openspec validate --all --strict` 通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
- [x] 3.6 容器重建并端到端验证：管理员后台登录 200、普通用户 403、未知身份 400、后台路由 SPA 回落 200、普通登录入口 200、权限码查询 200。

## 4. 文档

- [x] 4.1 新增 OpenSpec 变更 `admin-portal-separation`（proposal / design / tasks / 两个能力 spec delta：REQ-AUTH-009、REQ-ADMIN-FE-007～008）。
- [x] 4.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 5. 遗留

- 后台仍与普通端同源共享令牌（同一浏览器同一时间仅保留一份登录态），如需独立会话需改为独立令牌存储键或独立域名。
- 后台独立工程、独立端口部署不在本次范围。
- `DEAL_MANAGE` / `FILE_MANAGE` 权限对应的独立后台页面尚未提供。
