# 变更提案：后台货源列表与文件管理独立页面

## 1. 变更背景

后台独立布局（`AdminLayout`）已提供用户管理、司机管理、订单管理、审核管理、角色权限、系统配置与审计日志页面，但仍缺少两个独立页面：

1. **后台货源列表**：货源审核已取消（`freight-publishing-adjust`），后台不再有货源入口，管理员与审核员无法查看平台全部货源。货源由发布人自行上架后，后台仍需要只读总览以便核查货源状态、审核状态与发布时间。
2. **后台文件管理**：文件管理接口与 `FILE_MANAGE` 权限码已具备（`GET /api/files` 对持有 `FILE_MANAGE` 的账号开放全量文件与上传人筛选、`GET /api/files/{id}/content` 下载、`DELETE /api/files/{id}` 逻辑删除），但缺少独立后台页面；仅持有 `FILE_MANAGE` 的账号登录后台时首页仅显示无页面可访问的提示。

## 2. 变更目标

1. 后端新增只读后台货源列表接口 `GET /api/admin/freights`（分页、关键字、货源状态与审核状态筛选、白名单排序），沿用既有模块权限码 `FREIGHT_AUDIT`（货源权限码保留兼容，不新增权限码），无权限返回 403 并写 `FREIGHT` / `ACCESS_DENIED` / `FREIGHT` 失败审计。
2. 前端新增后台货源列表页面 `/admin/freights`（菜单「货源管理」），只读展示全部货源关键字段与最近审核信息，不提供审核、修改、上架等写操作。
3. 前端新增后台文件管理页面 `/admin/files`（菜单「文件管理」），复用既有文件列表、内容下载与逻辑删除接口，提供分类、状态与上传人筛选、下载与删除（已删除文件只读），不提供上传入口。
4. 后台菜单（`AdminLayout`）、默认入口（`AdminIndexView`）与路由补充以上两个页面，并按权限码控制可见性；不新增权限码、不修改数据库结构、无新迁移。

## 3. 范围

### 3.1 包含

- 后端：
  - Application：`AdminQueryModels` 新增 `AdminFreightQueryRequest`、`AdminFreightListItemDto`、`AdminFreightPageDto`；`IAdminQueryService` 新增 `GetFreightsPageAsync`。
  - Infrastructure：`AdminQueryService.GetFreightsPageAsync`（权限判定与失败审计、关键字匹配、货源/审核状态筛选、排序白名单、分页、不返回敏感字段）。
  - WebApi：`AdminController` 新增 `GET api/admin/freights`。
  - 测试：`AdminQueryServiceTests` 新增 3 项集成测试（字段与筛选排序分页、权限允许与拒绝及失败审计、非法参数校验）。
- 前端：
  - `types/models.ts` 新增 `AdminFreightListItemDto`、`AdminFreightPageDto`；`api/index.ts` 新增 `getAdminFreightsApi`。
  - 新增 `views/admin/AdminFreightsView.vue`、`views/admin/AdminFilesView.vue`。
  - `router/index.ts` 新增 `/admin/freights`、`/admin/files`；`AdminLayout.vue` 菜单与 `activeMenu`、`AdminIndexView.vue` 入口与提示文案同步更新。
  - 文件管理页复用既有 `getFilePageApi`、`deleteFileApi` 与 `downloadBlob`。
- 文档：新增 OpenSpec 变更 `admin-freight-and-file-pages`（`REQ-FREIGHT-037`、`REQ-ADMIN-FE-015`、`REQ-ADMIN-FE-016`）；同步 README、AI 交接文档、已知限制文档与项目日志。

### 3.2 不包含

- 不恢复货源审核流程或后台货源审核页：后台货源列表为只读，`FreightStatus.PendingAudit` 与 `FREIGHT_AUDIT` 权限码仅保留兼容。
- 不提供后台货源修改、上架、下架、暂停、删除等写操作（仍由发布人本人在普通端操作）。
- 不新增文件上传入口（上传仍由普通端「我的文件」提供）；不新增文件管理后端接口（复用既有 `GET api/files`、`GET api/files/{id}/content`、`DELETE api/files/{id}`）。
- 不新增权限码、不修改现有权限种子的名称与描述、不修改数据库结构、无新迁移。
- 前端单元测试 / E2E 工具链。

## 4. 影响

- 后端新增 1 个只读接口（`GET api/admin/freights`），无数据库结构变化，既有角色默认权限映射不变（`PLATFORM_ADMIN` 与 `PLATFORM_AUDITOR` 均持有 `FREIGHT_AUDIT` 与 `FILE_MANAGE`）。
- 后台侧边栏新增「货源管理」（`FREIGHT_AUDIT`）与「文件管理」（`FILE_MANAGE`）入口；仅持有 `FILE_MANAGE` 的账号登录后台后默认进入 `/admin/files`（不再停留在无入口提示页）。
- 后台货源列表不返回地址、联系人、联系电话等敏感信息；文件管理页删除他人文件仍受既有「`PLATFORM_ADMIN` 角色 + `FILE_MANAGE` 权限」约束，存在业务引用的文件仍不可删除。
