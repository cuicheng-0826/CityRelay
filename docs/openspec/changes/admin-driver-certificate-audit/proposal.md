# 司机证件审核后台模块

## 1. 背景

司机证件的提交审核与通过/拒绝端点（`POST /api/driver-certificates/{id}/audit|approve|reject`，
`DRIVER_AUDIT` 权限）早已具备，但平台侧没有任何查询入口：后台无司机证件审核页面，
`AdminQueryService` 无司机证件分页查询方法。此前排查确认刘飒提交的证件停留在「待审核」却无处可见。
README 待办清单长期登记「后台独立页面补齐：司机证件审核」。

## 2. 目标

在管理端后台「审核管理」中新增「司机证件审核」标签页，提供：

1. 证件列表查看（含历史版本）与审核状态展示（未提交/待审核/已通过/已拒绝/已过期）。
2. 按司机姓名（模糊）、手机号（完整号码精确，密文 HMAC 检索）、证件审核状态、
   更新时间范围筛选，支持基础排序与分页。
3. 证件详情预览（司机/所属用户/证件字段）与审核记录查看
   （证件行保留的最近审核意见、审核人、审核时间）。
4. 审核通过/驳回操作（复用既有端点；拒绝必须填写审核意见；携带 `rowVersion` 乐观并发）。

## 3. 范围

### 包含

- 后端：`AdminQueryModels` 新增 `AdminDriverCertificateQueryRequest`、
  `AdminDriverCertificateListItemDto`、`AdminDriverCertificatePageDto`。
- 后端：`IAdminQueryService` / `AdminQueryService` 新增 `GetDriverCertificatesPageAsync`
  （`DRIVER_AUDIT` 权限 + `ACCESS_DENIED` 失败审计；手机号经 `IdentityValueHash` HMAC 精确匹配，
  所属用户手机号脱敏展示）。
- 后端：`AdminController` 新增 `GET /api/admin/driver-certificates`；
  `RbacRules` 中 `DRIVER_AUDIT` 说明补充「查询司机证件审核列表」。
- 前端：新增 `views/admin/DriverCertificateAuditPanel.vue`（筛选表单、列表、详情弹窗、
  审核通过/拒绝弹窗）；`api/index.ts` 新增列表与审核 API；`AdminAuditView.vue`
  新增「司机证件审核」标签页（`DRIVER_AUDIT`）。
- 测试：新增 `DriverCertificateAuditQueryTests` 集成测试，全量回归。

### 不包含

- 不修改数据库结构、不新增迁移（不新增审核历史表；证件行仅保留最近一条审核信息，
  与车辆证件审核一致）；
- 不新增或删除权限码（复用 `DRIVER_AUDIT`）；
- 不改动司机证件提交审核、通过/拒绝的既有服务逻辑与端点行为；
- 不提供证件照图片预览下载（仅展示已上传标记，文件预览待文件管理模块统一处理）。

## 4. 验收标准

1. 持有 `DRIVER_AUDIT` 的账号可分页查询司机证件（含历史版本），返回司机姓名、司机编号、
   所属用户、脱敏手机号、证件类型、状态、版本、有效期、材料标记、审核意见与 `rowVersion`。
2. 筛选生效：司机姓名模糊匹配；手机号仅完整号码可命中（部分号码返回空集）；
   状态与更新时间范围过滤正确；非法状态值、非法分页参数、非法排序字段返回 400。
3. 无 `DRIVER_AUDIT` 权限返回 403 并写入 `DRIVER` / `ACCESS_DENIED` / `DRIVER` 失败审计；
   操作人账户禁用返回错误且不泄露数据。
4. 后台「司机证件审核」标签页可对当前版本且待审核的证件执行通过/拒绝；
   拒绝未填意见前端拦截；成功后列表刷新且状态与审核记录更新。
5. `dotnet build`、单元测试、新增与既有集成测试、`vue-tsc`、`npm run build`、
   容器重建与端到端验证、`openspec validate --all --strict` 全部通过。
