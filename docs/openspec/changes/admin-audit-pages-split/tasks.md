# tasks: admin-audit-pages-split

## 1. 前端

- [x] 1.1 新增 `views/admin/AdminAuditSwitchesView.vue`（审核开关独立页面：五个开关定义、状态计算、系统配置读写与刷新；`SYSTEM_CONFIG_MANAGE` 页面级校验，无权限提示且不请求）
- [x] 1.2 新增五个审核子页面视图（`AdminVehicleAuditView.vue`、`AdminDriverAuditView.vue`、`AdminDriverCertificateAuditView.vue`、`AdminVehicleCertificateAuditView.vue`、`AdminDealCloseAuditView.vue`：页面外壳 + 权限提示 + 挂载既有 Panel）
- [x] 1.3 删除 `views/admin/AdminAuditView.vue`（聚合页与页签结构）
- [x] 1.4 `router/index.ts`：新增 `audits/vehicle|driver|driver-certificates|vehicle-certificates|deal-close` 子路由与 `audit-switches`；`/admin/audits` 重定向 `/admin`
- [x] 1.5 `AdminLayout.vue`：「审核管理」改 `el-sub-menu`（五个子项按权限过滤）；「系统配置」改父级子菜单并将「审核开关」挂为其子项（`SYSTEM_CONFIG_MANAGE`；初版为系统配置上方顶级菜单项，同日按产品确认调整为子菜单子项）；`activeMenu` 对 `/admin/audits/*` 返回完整路径并新增 `/admin/audit-switches` 映射
- [x] 1.6 `AdminIndexView.vue`：入口列表替换为五子页（各自权限码）+ `/admin/audit-switches`

## 2. 验证

- [x] 2.1 `npx vue-tsc --noEmit -p tsconfig.json` 0 错误
- [x] 2.2 `npm run build` 成功（11.36s，产物含五个审核子页与审核开关页 chunk，无 `AdminAuditView` chunk）
- [x] 2.3 容器重建与端到端验证（容器 `healthy`；`/admin/audits` 与五个子页、`/admin/audit-switches` SPA 200；构建产物文案断言：审核开关页含五个开关与配置键、成交解除审核页含操作文案、`AdminLayout` 含子菜单与 `audit-switches`、入口 JS 引用新页面、`AdminAuditView` chunk 已消失；经代理 `/health` 200；审核开关入口调整后复验：`/admin/audit-switches` 与 `/admin/configs` SPA 200，`AdminLayout` chunk 含「系统配置」子菜单与「审核开关」子项文案）

## 3. 文档

- [x] 3.1 新增 OpenSpec 变更 `admin-audit-pages-split`（proposal / design / tasks / spec delta：MODIFIED `REQ-ADMIN-FE-002/012/013/014×2/018`，ADDED `REQ-ADMIN-FE-019/020`）
- [x] 3.2 `openspec validate --all --strict` 通过（37/37，9 基线 + 28 活跃）
- [x] 3.3 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
