# 设计：审核开关独立页面与审核管理子菜单拆分

## 1. 页面与路由结构

### 1.1 路由（`router/index.ts` admin children）

| 路径 | 名称 | 视图 | 标题 | 页面权限 |
|---|---|---|---|---|
| `audits` | — | redirect `/admin` | — | — |
| `audits/vehicle` | `admin-vehicle-audit` | `AdminVehicleAuditView.vue` | 车辆审核 | `VEHICLE_AUDIT` |
| `audits/driver` | `admin-driver-audit` | `AdminDriverAuditView.vue` | 司机审核 | `DRIVER_AUDIT` |
| `audits/driver-certificates` | `admin-driver-certificate-audit` | `AdminDriverCertificateAuditView.vue` | 司机证件审核 | `DRIVER_AUDIT` |
| `audits/vehicle-certificates` | `admin-vehicle-certificate-audit` | `AdminVehicleCertificateAuditView.vue` | 车辆证件审核 | `VEHICLE_AUDIT` |
| `audits/deal-close` | `admin-deal-close-audit` | `AdminDealCloseAuditView.vue` | 成交解除审核 | `DEAL_MANAGE` |
| `audit-switches` | `admin-audit-switches` | `AdminAuditSwitchesView.vue` | 审核开关 | `SYSTEM_CONFIG_MANAGE` |

- `/admin/audits` 不再有聚合页，直接重定向 `/admin`：后台首页 `AdminIndexView` 按权限跳转首个可访问页面（入口列表含五个子页与审核开关页），避免固定跳到无权限子页。
- 路由守卫维持既有 `/admin/**` 登录与后台权限判定；子页内再做权限码级校验。

### 1.2 页面视图

- 五个审核子页面视图结构一致：`page-container/page-card` 外壳 + 无权限警告（`auth.permissionsLoaded && !allowed`）+ 加载中提示 + 挂载既有 Panel；`onMounted` 先 `auth.loadPermissions()` 再决定是否渲染 Panel（无权限不挂载、不发起请求）。
- Panel 组件（`VehicleAuditPanel`、`DriverAuditPanel`、`DriverCertificateAuditPanel`、`VehicleCertificateAuditPanel`、`DealCloseAuditPanel`）零改动，原页签内交互语义原样保留（含开关关闭提示条与一键自动通过/自动确认按钮）。

## 2. 审核开关独立页面（`AdminAuditSwitchesView.vue`）

- 权限：`SYSTEM_CONFIG_MANAGE`；无权限展示「当前账号没有审核开关管理权限（需要 SYSTEM_CONFIG_MANAGE）。」且不请求。
- 内容迁移自原 `AdminAuditView.vue` 控制区：五个开关定义（司机档案、司机证件、车辆资料、车辆证件、成交解除人工审核）、状态计算（`isSwitchOn`：`isEnabled` 且取值 `true/1`）、查询（关键字 `MANUAL_AUDIT_ENABLED`，pageSize 100）、切换（存在则 `PUT` 携带 `rowVersion` 与分组 `AUDIT`，不存在则 `POST`）、成功刷新与提示。
- 提示文案补充「也可在系统配置页直接维护对应配置键」。
- 菜单入口为「系统配置」父级子菜单的子项（与系统配置页面子项同级并列；初版为系统配置上方顶级菜单项，同日按产品确认调整）。

## 3. 侧边菜单与高亮（`AdminLayout.vue`）

- 「审核管理」改为 `el-sub-menu`（index `/admin/audits-menu`，图标 `Checked`），可见条件 `canViewAudits = 任一 VEHICLE_AUDIT/DRIVER_AUDIT/DEAL_MANAGE`；五个 `el-menu-item` 子项 index 为完整路径，各自按权限码 `v-if` 过滤。
- 「审核开关」为一级菜单项（`SYSTEM_CONFIG_MANAGE`），位于「角色权限」与「系统配置」之间。
- `activeMenu`：`/admin/audits/*` 前缀返回完整路径（高亮子项并自动展开父级）；`/admin/audit-switches` 返回自身；其余维持既有映射。

## 4. 后台首页入口（`AdminIndexView.vue`）

入口列表替换为：用户管理、司机管理、货源管理、订单管理、五个审核子页（各自权限码）、文件管理、角色权限、审核开关、系统配置、审计日志；无任何权限仍展示「暂无可访问的后台管理页面」提示。

## 5. 兼容与取舍

- 聚合页删除后，原 `/admin/audits` 直链经重定向与索引页按权限落位；文档中旧路径描述随本轮同步更新。
- 信息架构收益：审核管理页不再承载开关控制区，子页面互不挤压；开关维护与系统配置同域同权限，认知一致。
- 不新增权限码与后端改动；Panel 组件复用保证行为与既有集成/端到端语义一致。
