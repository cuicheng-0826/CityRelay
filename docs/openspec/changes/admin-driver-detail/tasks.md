# 任务清单：后台司机详细操作（司机详情与关联证件查看）

## 1. 后端

- [x] 1.1 `AdminQueryModels` 新增 `AdminDriverDetailDto`、`AdminDriverCertificateDto`；`IAdminQueryService` 新增 `GetDriverDetailAsync`。
- [x] 1.2 `AdminQueryService.GetDriverDetailAsync`：`driverId` 校验、`DRIVER_AUDIT` 权限判定与失败审计、司机与所属用户联查、登录身份脱敏、证件按 `DriverId` 过滤（当前版本在前）、司机不存在抛 `KeyNotFoundException`。
- [x] 1.3 `AdminController` 新增 `GET api/admin/drivers/{driverId}`，复用 `ExecuteAsync` 异常映射；无数据库结构变更、无新迁移。
- [x] 1.4 集成测试 `AdminQueryServiceTests` 新增 3 项：有证件详情与归属隔离、无证件空列表、权限拒绝与不存在/非法 ID。

## 2. 前端

- [x] 2.1 `types/models.ts` 新增 `AdminDriverCertificateDto`、`AdminDriverDetailDto`；`api/index.ts` 新增 `getAdminDriverDetailApi`。
- [x] 2.2 `AdminDriversView.vue` 操作列新增「详细」按钮（列宽 120 → 170）。
- [x] 2.3 详情弹窗展示司机信息（含所属用户、脱敏登录身份、审核信息）与证件信息表格（证件编号、证件类型、状态、版本、签发日期、有效期至、证件号码设置情况、证件照片上传情况、审核意见）；无证件时在证件信息区域明确展示「暂时无」。
- [x] 2.4 数据归属与竞态处理：自增序号丢弃过期响应、校验 `result.id === row.id`、失败时清空并关闭弹窗、关闭时重置详情状态。

## 3. 验证

- [x] 3.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 3.2 单元测试 134 / 134 通过。
- [x] 3.3 集成测试全量通过（331 / 331，含新增 3 项，耗时 20m36s，见验证记录）。
- [x] 3.4 前端 `npx vue-tsc --noEmit` 0 错误；`npm run build` 成功。
- [x] 3.5 `openspec validate --all --strict` 通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
- [x] 3.6 容器重建并端到端验证：管理员查询有证件司机详情 200（证件字段正确）、无证件司机返回空列表、未认证 401、普通用户 403、不存在司机 404、非法 ID 400。

## 4. 文档

- [x] 4.1 新增 OpenSpec 变更 `admin-driver-detail`（proposal / design / tasks / `REQ-DV-030`、`REQ-ADMIN-FE-011`）。
- [x] 4.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。
