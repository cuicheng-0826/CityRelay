# 变更提案：审核开关独立页面与审核管理子菜单拆分

## 1. 变更背景

后台「审核管理」页（`/admin/audits`，`AdminAuditView.vue`）经多轮扩展后同时承载：`SYSTEM_CONFIG_MANAGE` 的「审核开关」控制区（五个开关）与五个审核页签（车辆审核、司机审核、司机证件审核、车辆证件审核、成交解除审核）。单页聚合导致页面过长、页签区展示空间被压缩，信息架构不再清晰。

经确认（2027-01-01），按以下方式拆分：

1. 「审核开关」从审核管理页移出，独立成页面，归属系统配置管理域（同一 `SYSTEM_CONFIG_MANAGE` 权限）。
2. 「审核管理」改为父级子菜单，五个审核页签各自拆分为独立子页面（复用既有审核面板组件，交互与权限语义不变）。

## 2. 变更目标

1. 新增「审核开关」独立页面 `/admin/audit-switches`（`SYSTEM_CONFIG_MANAGE`）：承载原审核管理页内的审核开关控制区，展示司机档案、司机证件、车辆资料、车辆证件、成交解除五个人工审核开关并支持切换；侧边菜单入口为「系统配置」父级子菜单的子项（与系统配置页同级并列，同一 `SYSTEM_CONFIG_MANAGE` 权限；同日由顶级菜单项调整为子菜单子项）；系统配置页仍为等价维护入口。
2. 侧边菜单「审核管理」改为父级子菜单（`el-sub-menu`，任一 `VEHICLE_AUDIT`/`DRIVER_AUDIT`/`DEAL_MANAGE` 可见），子项五项各自按权限码过滤：车辆审核 `/admin/audits/vehicle`（`VEHICLE_AUDIT`）、司机审核 `/admin/audits/driver`（`DRIVER_AUDIT`）、司机证件审核 `/admin/audits/driver-certificates`（`DRIVER_AUDIT`）、车辆证件审核 `/admin/audits/vehicle-certificates`（`VEHICLE_AUDIT`）、成交解除审核 `/admin/audits/deal-close`（`DEAL_MANAGE`）。
3. 五个审核子页面各自为独立页面视图，复用既有 `VehicleAuditPanel` / `DriverAuditPanel` / `DriverCertificateAuditPanel` / `VehicleCertificateAuditPanel` / `DealCloseAuditPanel` 组件；页面级权限校验：无权限展示提示且不发起请求（面板交互语义不变，含开关提示条与一键自动通过/自动确认）。
4. 删除聚合页 `AdminAuditView.vue`；`/admin/audits` 重定向至 `/admin`，由后台首页按权限跳转首个可访问子页。
5. 后台首页入口列表（`AdminIndexView.vue`）按各自权限码包含五个审核子页面与审核开关页面；`AdminLayout` 的 `activeMenu` 对审核子路径高亮对应子项。
6. 不改后端接口、权限码、面板组件内部交互与数据流；无数据库变更。

## 3. 范围

### 3.1 包含

- 前端：
  - 新增 `views/admin/AdminAuditSwitchesView.vue`（审核开关独立页面，迁移自 `AdminAuditView.vue` 控制区）。
  - 新增 `views/admin/AdminVehicleAuditView.vue`、`AdminDriverAuditView.vue`、`AdminDriverCertificateAuditView.vue`、`AdminVehicleCertificateAuditView.vue`、`AdminDealCloseAuditView.vue`（页面外壳 + 权限提示 + 挂载既有 Panel）。
  - 删除 `views/admin/AdminAuditView.vue`。
  - `router/index.ts`：新增五个审核子路由与 `/admin/audit-switches`；`/admin/audits` 重定向 `/admin`。
  - `AdminLayout.vue`：「审核管理」改 `el-sub-menu` 并挂五个子项（按权限过滤）；「系统配置」改为父级子菜单，「审核开关」为其子项（`SYSTEM_CONFIG_MANAGE`）；`activeMenu` 同步。
  - `AdminIndexView.vue`：入口列表更新为五子页 + 审核开关页。
- 文档：新增 OpenSpec 变更 `admin-audit-pages-split`（MODIFIED `REQ-ADMIN-FE-002`、`REQ-ADMIN-FE-012`、`REQ-ADMIN-FE-013`、`REQ-ADMIN-FE-014`、`REQ-ADMIN-FE-021`、`REQ-ADMIN-FE-018`，ADDED `REQ-ADMIN-FE-019`、`REQ-ADMIN-FE-020`）；同步 README、AI 交接文档、已知限制文档与项目日志。

### 3.2 不包含

- 不改后端接口、权限码定义、RBAC 映射、系统配置键与取值语义。
- 不改五个审核面板组件内部的列表、筛选、排序、分页、弹窗、提示条与一键操作逻辑。
- 不改成交解除人工审核开关默认状态与自动确认规则（见 `changes/deal-close-review-page-toggle/`）。

## 4. 影响

- **行为变化**：审核管理员从单页页签切换改为子菜单导航；审核开关维护入口从审核管理页内控制区改为独立页面（权限不变），侧边菜单入口由「审核管理」域移入「系统配置」子菜单（与系统配置页同级并列）；`/admin/audits` 不再是页面而是重定向。
- 纯前端调整，无后端与数据库影响；原有直链 `/admin/audits` 的使用方（文档、书签）经重定向与索引页按权限落位。
