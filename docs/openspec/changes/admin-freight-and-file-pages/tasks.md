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
