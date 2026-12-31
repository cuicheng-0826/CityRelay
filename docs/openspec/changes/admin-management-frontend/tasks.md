# 任务清单：后台管理前端页面与当前用户权限码查询

## 1. 后端当前用户权限码查询

- [x] 1.1 `RbacModels.cs` 新增 `MyPermissionsDto`。
- [x] 1.2 `IRbacService` 与 `RbacService` 新增 `GetMyPermissionsAsync`（启用角色 + 启用权限，账户校验，不写审计）。
- [x] 1.3 `RbacController` 新增 `GET /api/rbac/me/permissions`。
- [x] 1.4 `RbacServiceTests` 新增 2 项集成测试（权限集合过滤与异常账户）。
- [x] 1.5 解决方案编译 0 错误 0 警告。

## 2. 前端类型、接口与权限状态

- [x] 2.1 `types/models.ts` 与 `types/enums.ts` 增加 RBAC、系统配置、审计日志、待审核与审核处理类型、枚举与权限码常量。
- [x] 2.2 `api/index.ts` 增加对应接口封装（含 `getMyPermissionsApi`、平台侧司机状态、三类审核与 RBAC/配置/审计接口）。
- [x] 2.3 `stores/auth.ts` 增加权限码加载、单飞去重与权限判定方法；登录态切换时重置。
- [x] 2.4 `AppLayout.vue` 按权限码展示后台管理子菜单；`router/index.ts` 替换后台占位路由。

## 3. 后台管理页面

- [x] 3.1 `AdminIndexView.vue` 按权限跳转首个可访问后台模块；删除 `AdminPlaceholderView.vue`。
- [x] 3.2 `AdminAuditView.vue` 与车辆、司机、货源三个审核面板（分页、通过/拒绝、拒绝必填意见、司机平台侧禁用/恢复正常）。
- [x] 3.3 `AdminRbacView.vue`（角色、权限、用户角色三个标签页）。
- [x] 3.4 `AdminConfigView.vue`（筛选、分页、新建、编辑）。
- [x] 3.5 `AdminAuditLogView.vue`（筛选、分页、详情）。
- [x] 3.6 `npx vue-tsc --noEmit` 0 错误，`npm run build` 成功。

## 4. 回归验证

- [x] 4.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 4.2 单元测试全部通过（130 项，带 `--settings src/CityRelay.IntegrationTests/.runsettings`）。
- [x] 4.3 集成测试全部通过（289 项）。
- [x] 4.4 `openspec validate --all --strict` 通过。
- [x] 4.5 `dotnet ef migrations has-pending-model-changes` 无待变更。

## 5. 容器重建与端到端验证

- [x] 5.1 前端 `npm run build`、后端 `dotnet publish -c Release -o publish`。
- [x] 5.2 `docker-compose build` 并 `docker-compose up -d`，两个容器 `healthy`。
- [x] 5.3 以管理员账号经 `http://localhost:8080` 验证 `/api/rbac/me/permissions` 返回 8 个权限码。
- [x] 5.4 经代理验证后台接口：待审核列表（三类）、角色列表/权限清单、系统配置分页、审计日志分页均返回 200；普通用户访问 `/api/rbac/me/permissions` 返回空集合且访问后台接口 403。

## 6. 文档同步

- [x] 6.1 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。
