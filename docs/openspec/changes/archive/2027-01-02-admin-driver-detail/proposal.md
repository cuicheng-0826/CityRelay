# 变更提案：后台司机详细操作（司机详情与关联证件查看）

## 1. 变更背景

`admin-data-lists` 已提供后台全部司机列表与状态管理，但列表仅展示摘要字段，管理员无法在后台查看单个司机的完整档案与名下证件：

1. 司机列表没有「详细」按钮，无法查看司机所属用户、脱敏登录身份、审核信息等详情。
2. 无法查看该司机名下的证件信息（证件类型、证件编号、有效期等已有字段），也无法确认司机是否已关联证件。
3. 既有 `GET /api/drivers/{driverId}` 与 `GET /api/driver-certificates/drivers/{driverId}` 仅允许司机本人（`x.UserId == userId`）访问，后台账号无法复用。

## 2. 变更目标

1. 后端新增后台司机详情接口 `GET /api/admin/drivers/{driverId}`，要求 `DRIVER_AUDIT` 权限，返回司机档案字段、所属用户摘要（含脱敏登录身份）与该司机名下全部证件（当前版本在前、历史版本在后；无证件为空列表）。
2. 前端司机列表操作列新增「详细」按钮，弹窗展示司机详细信息与关联证件表格；未关联任何证件时在证件信息区域明确展示「暂时无」。
3. 接口按 `driverId` 精确查询并按 `DriverId` 过滤证件，前端校验返回详情与所选司机一致、丢弃过期响应，确保展示内容与当前司机准确关联。
4. 不新增权限码、不修改数据库结构、不新增迁移，不改变既有司机本人接口。

## 3. 范围

### 3.1 包含

- 后端：
  - Application：`AdminQueryModels` 新增 `AdminDriverDetailDto`、`AdminDriverCertificateDto`；`IAdminQueryService` 新增 `GetDriverDetailAsync`。
  - Infrastructure：`AdminQueryService.GetDriverDetailAsync`（`DRIVER_AUDIT` 判定 + 失败审计、司机与所属用户联查、登录身份脱敏、证件按司机过滤与排序）。
  - WebApi：`AdminController` 新增 `GET api/admin/drivers/{driverId}`。
  - 测试：`AdminQueryServiceTests` 新增 3 项集成测试（有证件详情与归属隔离、无证件空列表、权限拒绝与不存在/非法 ID）。
- 前端：
  - `types/models.ts` 新增 `AdminDriverCertificateDto`、`AdminDriverDetailDto`；`api/index.ts` 新增 `getAdminDriverDetailApi`。
  - `views/admin/AdminDriversView.vue` 操作列新增「详细」按钮与详情弹窗（司机信息描述列表 + 证件信息表格 + 无证件「暂时无」占位）。
- 文档：OpenSpec 变更 `admin-driver-detail`；同步 README、AI 交接文档、已知限制文档与项目日志。

### 3.2 不包含

- 数据库结构、EF 模型快照与 Migration 变更。
- 后台新增或修改司机证件（写操作）、证件照片文件下载与预览。
- 司机本人接口 `GET /api/drivers/{driverId}`、`GET /api/driver-certificates/drivers/{driverId}` 的权限调整。
- 证件号码明文展示（沿用既有口径：仅返回是否已设置证件号码，不返回密文、摘要或明文）。

## 4. 影响

- 后端新增 1 个只读接口，位于 `api/admin/drivers/{driverId}`，权限沿用 `DRIVER_AUDIT`；无权限返回 403 并写入 `DRIVER` / `ACCESS_DENIED` / `DRIVER` 失败审计。
- 司机不存在返回 404「司机档案不存在。」；司机 ID 非法返回 400。
- 前端司机列表操作列宽度由 120 调整为 170 以容纳「详细」按钮；弹窗仅在点击时按需请求，关闭后清空详情状态。
- 无数据库结构变更、无新权限码、无新迁移。
