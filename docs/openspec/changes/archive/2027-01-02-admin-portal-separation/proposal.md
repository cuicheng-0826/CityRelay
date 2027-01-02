# 变更提案：后台管理独立登录与页面隔离

## 1. 变更背景

上一阶段（`admin-management-frontend`）实现了审核管理、角色权限、系统配置、审计日志四个后台页面，但后台页面仍挂在普通端 `AppLayout` 与普通登录页 `/login` 之下：

1. 后台菜单与司机/货主菜单混在同一侧边栏，普通用户与管理员共用同一登录页与登录接口。
2. 普通登录页只校验账号存在与账户状态，不校验后台权限；无权限账号登录后只能看到空后台或被接口 403 拒绝。
3. 后台登录失效时统一回到普通登录页 `/login`，与后台入口不一致。

## 2. 变更目标

1. 后台管理使用独立登录页 `/admin/login` 与独立布局 `AdminLayout`，侧边栏仅包含后台管理模块，不出现司机/货主菜单。
2. 后端新增后台管理专用登录接口 `POST /api/auth/admin/login`：校验账户正常且至少具备一个经启用角色获得的启用权限，否则返回 403 且不创建会话。
3. 普通端（`AppLayout` 与 `/login`）彻底移除后台管理菜单与 `/admin/**` 路由，前后台页面、布局、路由守卫完全隔离。
4. 后台仍由同域 `http://localhost:8080/admin/` 提供（同一 SPA 产物，无需调整构建 base 与 Nginx 配置）。

## 3. 范围

### 3.1 包含

- 后端：
  - `PlatformRoleAuthorization.HasAnyPermissionAsync`：按 `UserRoles → Roles(启用) → RolePermissions → Permissions(启用)` 判断是否存在任一有效权限。
  - `IAuthService.AdminLoginAsync` / `AuthService` 实现：复用普通登录的身份校验与令牌签发，增加后台权限门槛；无权限抛出 `UnauthorizedAccessException`。
  - `AuthController` 新增 `POST /api/auth/admin/login`（成功 200、无后台权限 403、身份不存在或账户不可用 400）。
  - 集成测试 `AdminLoginIntegrationTests`（5 项）。
- 前端：
  - `views/admin/AdminLoginView.vue`：后台独立登录页，调用 `adminLoginApi`，携带 `forbidden` 提示。
  - `layouts/AdminLayout.vue`：后台独立布局，仅展示按权限过滤的后台菜单，退出登录回到 `/admin/login`。
  - 路由：新增 `/admin/login` 与 `/admin` 独立布局路由组；普通端 `AppLayout` 子路由移除全部 `/admin/**`。
  - 守卫：`/admin/**` 要求已登录且持有后台权限码；未登录跳 `/admin/login?redirect=`，已登录但无后台权限跳 `/admin/login?redirect=&forbidden=1`；已登录且有后台权限访问 `/admin/login` 自动进入 `/admin`。
  - `stores/auth.ts`：新增 `adminLogin`、`hasAdminAccess`；`api/index.ts` 新增 `adminLoginApi`；`http.ts` 将后台登录接口排除在 401 刷新重试之外，后台路径登录失效跳转 `/admin/login`。
  - `AppLayout.vue`：移除后台菜单与权限码加载。

### 3.2 不包含

- 后台新增业务模块页面（成交解除审核、文件管理独立页面等仍沿用既有范围）。
- 数据库结构、EF 模型快照与 Migration 变更。
- 前后台登录态隔离（仍共享同源本地令牌；后台登录成功会覆盖当前浏览器令牌）。
- 独立前端工程、独立端口或独立域名部署。
- 普通端登录页不提供后台入口链接。

## 4. 影响

- 后端新增 1 个匿名接口与 1 个内部权限判定辅助方法，不改变普通登录、刷新、退出行为与数据库结构。
- 前端新增 2 个页面/布局（`AdminLoginView`、`AdminLayout`），普通端菜单减少「后台管理」子菜单。
- 管理员需从 `/admin/login` 或 `/admin` 进入后台；普通登录页不再能进入后台页面。
- OpenSpec 变更涉及 `account-and-access`（REQ-AUTH-017）与 `frontend-admin`（REQ-ADMIN-FE-007、008）两个能力。
