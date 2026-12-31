# 设计说明：后台管理独立登录与页面隔离

## 1. 总体方案

后台管理仍在同一前端工程 `src/cityrelay-web` 与同一 SPA 产物内，通过独立路由、独立布局与独立登录页实现与普通端隔离；后端补充后台管理专用登录接口作为身份门槛。

| 关注点 | 普通端 | 后台管理端 |
| --- | --- | --- |
| 登录页 | `/login`（支持注册链接） | `/admin/login`（无注册链接） |
| 登录接口 | `POST /api/auth/login` | `POST /api/auth/admin/login` |
| 布局 | `AppLayout`（工作台/司机/货主菜单） | `AdminLayout`（仅后台菜单） |
| 路由 | `/` 下业务页面 | `/admin` 下后台页面（独立路由组） |
| 守卫 | 未登录跳 `/login` | 未登录/无权限跳 `/admin/login` |
| 令牌存储 | 同源 `localStorage` | 同源 `localStorage`（共享） |
| 访问地址 | `http://localhost:8080/` | `http://localhost:8080/admin/`（同域路径） |

## 2. 后端：后台登录接口

- 路由：`POST /api/auth/admin/login`，匿名访问，请求体沿用 `LoginRequest`（`providerCode`、`providerAppScope`、`identityValue`），响应沿用 `AuthTokenResponse`。
- 校验顺序（`AuthService.AuthenticateAsync` 私有方法统一两种登录）：
  1. 参数非空校验与身份定位（`ProviderCode + ProviderAppScope + IdentityValueHash`）；
  2. 身份不存在 → `InvalidOperationException`（控制器映射 400）；
  3. 用户状态非 `Normal` → `InvalidOperationException`（400）；
  4. 仅后台登录：`PlatformRoleAuthorization.HasAnyPermissionAsync` 要求至少存在一条 `UserRoles → Roles(IsEnabled=Enabled) → RolePermissions → Permissions(IsEnabled=true)` 路径，否则抛出 `UnauthorizedAccessException`（控制器映射 403），不更新 `LastLoginAt`、不创建 `UserSessions` 记录；
  5. 通过后与普通登录一致：更新 `LastLoginAt/UpdatedAt`、写会话与刷新令牌、签发访问令牌。
- 普通登录 `LoginAsync` 逻辑与响应保持不变。
- 选择在执行权限判定前不改动任何数据，确保被拒绝的登录不留下会话与登录时间痕迹。

## 3. 前端：路由与布局

### 3.1 路由结构

```text
/login                             普通登录（无后台入口）
/register                          普通注册
/                                  普通端 AppLayout（业务页面，不含 /admin/**）
/admin/login                       后台独立登录页（公开）
/admin                             AdminLayout（需后台权限）
  ├─ ''                            后台首页（按权限跳转首个可访问模块）
  ├─ audits                        审核管理
  ├─ rbac                          角色权限
  ├─ configs                       系统配置
  └─ audit-logs                    审计日志
```

- 普通端 `AppLayout` 子路由移除原 `admin`、`admin/audits`、`admin/rbac`、`admin/configs`、`admin/audit-logs`，不再引用任何后台页面组件。
- `/admin/**` 路由组使用 `meta.requiresAdmin = true`，守卫通过 `to.matched` 判断。
- 同域路径 `/admin/` 直接复用现有 Nginx `try_files ... /index.html` 回落与 `/assets/` 静态资源，无需修改 `vite.config.ts` 的 `base` 或 `nginx/default.conf`。

### 3.2 守卫规则

1. `/admin/login`：若已登录且 `loadPermissions()` 后 `hasAdminAccess` 为真，进入 `/admin`；否则展示后台登录页（普通用户已登录时仍可在此页切换为管理员账号登录）。
2. 其他公开页（`/login`、`/register`）：已登录跳 `/`（原行为）。
3. `/admin/**`：未登录 → `/admin/login?redirect=<原地址>`；已登录 → 加载权限码，若无任何后台权限码 → `/admin/login?redirect=<原地址>&forbidden=1`，登录页展示提示；有权限则放行。
4. 普通业务页：未登录 → `/login?redirect=<原地址>`（原行为）。

### 3.3 令牌与失效处理

- 同源共享令牌（`cityrelay.accessToken` 等），未新增独立存储键；后台登录成功覆盖当前令牌并重置权限码缓存。
- `http.ts`：
  - `isAuthEndpoint` 增加 `/api/auth/admin/login`（不触发 401 刷新重放，也不由拦截器重复弹错）；
  - `redirectToLogin()` 在路径以 `/admin` 开头时跳转 `/admin/login?redirect=...`，且已在 `/admin/login` 时不重复跳转；普通路径仍跳 `/login`。

### 3.4 权限与菜单

- `auth.hasAdminAccess`：`permissions` 中命中任一 `PermissionCodes`（8 个权限码）即为真，与后端后台登录「至少一个有效权限」口径一致。
- `AdminLayout` 菜单：审核管理（任一审核权限码）、角色权限（`RBAC_MANAGE`）、系统配置（`SYSTEM_CONFIG_MANAGE`）、审计日志（`AUDIT_LOG_VIEW`）；不展示工作台、司机、货主、个人资料等普通端入口。
- 仅持有 `DEAL_MANAGE` / `FILE_MANAGE` 的账号可登录后台，但当前无对应独立页面，`AdminIndexView` 给出明确提示。
- 前端权限码仅控制入口可见性，真实授权仍由后端 RBAC 判定。

## 4. 影响与边界

- 无数据库结构、EF 模型、Migration 变更。
- 不修改 Nginx 配置与 compose：后台与普通端共用 `cityrelay-web` 容器与 `http://localhost:8080`，后台入口为 `http://localhost:8080/admin`。
- 管理员账号与普通账号共用 `Users` / `UserIdentities` 与登录身份作用域（`CITYRELAY_WEB`），无需新增账号体系。
- 边界：同一浏览器同一时间仅保留一份登录态（后台登录会替换普通端登录态，反之亦然）。
