# tasks: admin-freight-and-file-pages

## 1. 后端

- [x] 1.1 `AdminQueryModels` 新增 `AdminFreightQueryRequest`、`AdminFreightListItemDto`（不含地址、联系人、电话等敏感字段）、`AdminFreightPageDto`；`IAdminQueryService` 新增 `GetFreightsPageAsync`
- [x] 1.2 `AdminQueryService` 实现 `GetFreightsPageAsync`（`FREIGHT_AUDIT` 权限与失败审计、关键字匹配货源编号/标题/货物名称/货主昵称、货源状态与审核状态筛选、排序白名单与分页）
- [x] 1.3 `AdminController` 新增 `GET api/admin/freights`（只读；沿用 `FREIGHT_AUDIT` 权限码，不新增权限码、无新迁移）

## 2. 前端

- [x] 2.1 `types/models.ts` 新增 `AdminFreightListItemDto`、`AdminFreightPageDto`；`api/index.ts` 新增 `getAdminFreightsApi`
- [x] 2.2 新增 `views/admin/AdminFreightsView.vue`（`/admin/freights`，只读货源列表：关键字、货源状态、审核状态筛选，服务端排序、分页、省市名称映射、期望价与审核状态展示）
- [x] 2.3 新增 `views/admin/AdminFilesView.vue`（`/admin/files`，复用既有文件列表/下载/删除接口：分类、状态、上传人 ID 筛选，下载与二次确认删除，已删除只读、存储异常仅可删、无上传入口）
- [x] 2.4 `router/index.ts` 新增 `/admin/freights`、`/admin/files`；`AdminLayout.vue` 菜单与 `activeMenu`、`AdminIndexView.vue` 入口与提示文案同步更新

## 3. 测试与验证

- [x] 3.1 集成测试：`AdminQueryServiceTests` 新增 3 项（字段与筛选排序分页、审核员允许与普通用户拒绝并写失败审计、非法参数校验）；定向 15/15 通过
- [x] 3.2 全量集成测试复跑通过（391 + 3 = 394 项，23m21s）
- [x] 3.3 单元测试 134/134 通过；`dotnet build CityRelay.sln` 0 错误 0 警告
- [x] 3.4 前端 `npm run type-check` 0 错误、`npm run build` 成功
- [x] 3.5 容器重建与端到端验证（`GET /api/admin/freights` 权限/筛选/排序/分页/非法参数/失败审计、后台文件列表筛选与权限边界、`/admin/freights` 与 `/admin/files` SPA 回落与构建产物文案、菜单入口）
- [x] 3.6 `openspec validate --all --strict` 通过

## 4. 文档

- [x] 4.1 新增 OpenSpec 变更 `admin-freight-and-file-pages`（proposal / design / tasks / `REQ-FREIGHT-037`、`REQ-ADMIN-FE-015`、`REQ-ADMIN-FE-016`）
- [x] 4.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

## 5. 货源列表操作列（追加）

- [x] 5.1 `AdminQueryModels` 列表项新增 `rowVersion`；`IAdminFreightService` / `AdminFreightService` 新增后台货源状态变更（仅上架/恢复上架/下架，`PLATFORM_ADMIN` + `FREIGHT_AUDIT` 双重校验，失败审计、成功审计 `FREIGHT_STATUS_CHANGE`、上架历史、并发与状态校验）
- [x] 5.2 `AdminController` 新增 `PUT api/admin/freights/{freightId}/status`；`EnsureActiveOperatorAsync` 顺序与参数校验对齐后台写操作
- [x] 5.3 `MyPermissionsDto` 新增 `RoleCodes`，`RbacService.GetMyPermissionsAsync` 返回启用角色编码；前端 `auth` store 保存角色码并提供 `hasRole`
- [x] 5.4 `AdminFreightsView.vue` 新增末尾固定「操作」列（查看、上架/恢复上架/下架、不可操作/无权限禁用提示）与只读详情弹窗；`api/index.ts` 新增 `changeAdminFreightStatusApi`；`types/enums.ts` 新增 `RoleCodes`
- [x] 5.5 集成测试：新增 `AdminFreightServiceTests` 4 项（上架/恢复上架/下架与历史/审计/幂等、权限拒绝与失败审计、非法状态与业务校验、参数与并发冲突）；更新 `AdminQueryServiceTests`（`rowVersion` 断言）与 `RbacServiceTests`（`roleCodes` 断言）；定向 30/30 通过
- [x] 5.6 后端构建 0 错误 0 警告、单元 134/134、前端 `vue-tsc` 0 错误、`npm run build` 成功
- [x] 5.7 全量集成测试复跑通过（394 + 4 = 398 项，24m09s，0 失败 0 跳过）
- [x] 5.8 容器重建与端到端验证（管理员上架/下架/恢复上架、审核员 403 与按钮禁用展示、过期/已成交/非法参数/并发 409、无权限 401、`me/permissions` 返回 `roleCodes`、操作列与详情弹窗构建产物；真实容器 65/65 项通过）
- [x] 5.9 `openspec validate --all --strict` 复验通过（35/35）并同步文档与项目日志
