# 设计说明：后台管理前端页面与当前用户权限码查询

## 1. 当前用户权限码接口

- 路径：`GET /api/rbac/me/permissions`，仅要求已登录（`AccountStatusMiddleware` 已拦截禁用/注销账户）。
- 服务：`IRbacService.GetMyPermissionsAsync(userId)`，先执行 `EnsureActiveOperatorAsync`，再按
  `UserRoles → Roles(IsEnabled = Enabled) → RolePermissions → Permissions(IsEnabled = true)` 取
  `Distinct`、`OrderBy` 后的权限码集合。
- 不要求 `RBAC_MANAGE`，不写审计日志（只读自身权限，不涉及业务变更）。
- 返回模型 `MyPermissionsDto { permissionCodes: string[] }`。

## 2. 前端权限状态与菜单

- `stores/auth.ts` 增加 `permissions`、`permissionsLoaded` 与 `loadPermissions(force)`：
  并发调用共享同一请求（`permissionsPromise`）；请求失败置空集合并标记已加载，不弹全局提示（接口使用 `silent`）。
- 登录/注册成功与登出时重置权限状态，避免切换账号后沿用旧权限。
- `AppLayout.vue` 在挂载时并行加载司机档案与权限码；后台管理子菜单按权限码展示：
  - 审核管理：任一 `VEHICLE_AUDIT` / `DRIVER_AUDIT` / `FREIGHT_AUDIT`；
  - 角色权限：`RBAC_MANAGE`；
  - 系统配置：`SYSTEM_CONFIG_MANAGE`；
  - 审计日志：`AUDIT_LOG_VIEW`。
- 后台页面在权限码加载完成后渲染；无权限时展示明确提示而不发起列表请求。

## 3. 后台页面结构

- `/admin`：`AdminIndexView` 按权限顺序跳转首个可访问模块（审核 → 角色权限 → 系统配置 → 审计日志），无权限时提示。
- `/admin/audits`：`AdminAuditView` 按权限展示车辆/司机/货源三个标签页，面板懒加载：
  - 待审核列表分页接口分别为 `vehicle-audits/pending`、`driver-audits/pending`（`pageNumber/pageSize`）与 `freight-audits/pending`（`pageIndex/pageSize`）。
  - 通过/拒绝弹窗透传列表项 `rowVersion`；拒绝必须填写 `auditRemark`。
  - 司机面板额外提供平台侧禁用/恢复正常（`PUT /api/drivers/{id}/platform-status`）。
- `/admin/rbac`：`AdminRbacView` 三个标签页：
  - 角色：新建、编辑（角色编码不可改）、启用/禁用（`status` + `rowVersion`）。
  - 分配权限弹窗：权限清单与已分配集合对照，逐项分配/撤销。
  - 权限：新建、编辑、启用/禁用（`isEnabled`）。
  - 用户角色：按用户 ID 查询、分配角色、撤销角色。
- `/admin/configs`：`AdminConfigView` 筛选（分组、关键字、启用状态）、分页、新建、编辑（`rowVersion` 并发）。
- `/admin/audit-logs`：`AdminAuditLogView` 多条件筛选（链路、操作人 ID/类型、模块、操作、资源类型/标识、结果、本地时间范围转 UTC ISO）、分页与详情弹窗。

## 4. 构建与部署影响

- 前端 `npm run build` 生成新 `dist/`，镜像构建方式不变（宿主机构建 + Nginx 静态托管与反向代理）。
- 后端新增接口需重新 `dotnet publish` 并重建 `cityrelay-api:local` 镜像。
