# 变更提案：后台管理前端页面与当前用户权限码查询

## 1. 变更背景

前端首期工程（`src/cityrelay-web`）已落地认证与核心业务主流程，后台审核、角色权限、系统配置、审计日志四个管理入口仅以占位页呈现。后端对应接口与 RBAC 权限判定已全部就绪，但前端缺少：

1. 后台四个管理页面，无法在界面上完成待审核处理、角色权限维护、系统配置维护与审计日志查询。
2. 当前用户有效权限码查询能力，前端只能按业务身份展示入口，无法按权限码隐藏后台菜单与操作按钮，普通用户进入后台页只能等待接口返回 403。

## 2. 变更目标

1. 实现后台管理前端页面：审核管理（车辆/司机/货源待审核列表与处理）、角色权限（角色、权限、用户角色）、系统配置、审计日志。
2. 新增后端只读接口 `GET /api/rbac/me/permissions`，返回当前用户经启用角色获得的启用权限码集合。
3. 前端登录后加载权限码，按权限码展示后台管理菜单与后台页面；无权限访问页面时给出明确提示。
4. 保持既有接口契约、数据库结构与权限判定逻辑不变。

## 3. 范围

### 3.1 包含

- 后端：`MyPermissionsDto`、`IRbacService.GetMyPermissionsAsync`、`RbacService` 实现、`RbacController` 新增 `GET /api/rbac/me/permissions`；集成测试补充（管理员/审核员/普通用户/禁用角色/禁用权限/异常用户）。
- 前端类型与接口封装：RBAC、系统配置、审计日志、待审核分页与审核处理 DTO 及 API 函数；后台角色状态、审计结果枚举与权限码常量。
- 前端认证状态：`loadPermissions`、`hasPermission`、`hasAnyPermission`，登录态切换时重置。
- 前端页面：
  - `admin/AdminIndexView.vue`（按权限跳转首个可访问后台模块）。
  - `admin/AdminAuditView.vue` 与 `VehicleAuditPanel.vue`、`DriverAuditPanel.vue`、`FreightAuditPanel.vue`。
  - `admin/AdminRbacView.vue`（角色管理、权限管理、用户角色三个标签页）。
  - `admin/AdminConfigView.vue`。
  - `admin/AdminAuditLogView.vue`（多条件筛选、分页、详情）。
- 布局菜单：后台管理子菜单按权限码展示；权限码加载失败按无后台权限处理，不阻断前台页面。
- 移除 `AdminPlaceholderView.vue`。

### 3.2 不包含

- 新增后台业务接口（除当前用户权限码查询外，全部复用既有接口）。
- 后台端「成交解除审核」「文件管理」「司机证件审核」等未在首期后台页面中提供的独立管理页面。
- 数据库结构、EF 模型快照与 Migration 变更。
- 前端单元测试 / E2E 测试与 ESLint、Prettier 工具链。
- 按钮级权限的服务端信任问题：前端隐藏入口不构成授权，真实授权仍由后端接口判定。

## 4. 影响

- 后端新增 1 个只读接口与 2 项集成测试，不改变数据库结构与既有行为。
- 前端新增 8 个后台相关页面/组件，替换原占位页与通用 `:module` 路由。
- 菜单可见性由「业务身份」扩展为「业务身份 + 后台权限码」，普通用户不展示后台管理菜单。
- OpenSpec 新增 `frontend-admin` 能力规格，共 6 条需求。
