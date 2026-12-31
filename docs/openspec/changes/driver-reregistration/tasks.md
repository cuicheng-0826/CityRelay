# 任务清单：司机注销后重新建立司机档案

## 1. 后端数据模型与迁移

- [x] 1.1 `DriverConfiguration` 将 `UQ_Drivers_UserId`（唯一约束）改为过滤唯一索引 `UX_Drivers_UserId_Active`（`(UserId) WHERE DriverStatus <> 3`）；移除 `User.Driver` 一对一导航，改为 `WithMany()` 映射，外键 `FK_Drivers_Users` 不变。
- [x] 1.2 生成 EF 迁移 `20261231113100_DriverReregistration`（`DropUniqueConstraint UQ_Drivers_UserId` + `CreateIndex UX_Drivers_UserId_Active` 唯一过滤索引），核对无多余结构变化，`has-pending-model-changes` 无待变更。
- [x] 1.3 核对 EF 模型快照更新且数据库脚本 `R3.1` 建库脚本未改动，结构差异登记到数据库文档。

## 2. 后端服务与查询口径

- [x] 2.1 `DriverManagementService.CreateAsync`：仅当存在未注销档案（`DriverStatus <> Cancelled`）时拒绝重复建立；已注销后允许创建新档案（新 `DriverNo`、`Normal`、`NotSubmitted`）。
- [x] 2.2 `DriverManagementService.GetByUserIdAsync`：按用户取最新一份档案。
- [x] 2.3 `DriverQualificationService.EvaluateAsync`：按用户取最新一份档案判定资格。
- [x] 2.4 `QuotationManagementService.GetByFreightAsync` 与 `FreightDealService.GetByFreightAsync`：非发布人按该用户全部司机档案过滤本人报价/成交记录，消除多档案下 `SingleOrDefault` 异常。
- [x] 2.5 `FreightBrowseService.BrowseAsync` 与 `CanAccessFreightAsync`：指定司机可见判定仅使用当前未注销档案。
- [x] 2.6 `DriverAuditService`：待审核列表排除已注销档案；审核时拒绝已注销档案。
- [x] 2.7 `DriverController` 注释与接口口径同步（复用 `POST /api/drivers`、`GET /api/drivers/current`，无契约变更）。

## 3. 后端测试

- [x] 3.1 `DriverManagementServiceTests` 新增 4 项：注销后重新建立、禁用档案拒绝重建、多次注销重建保留历史、过滤唯一索引兜底。
- [x] 3.2 `DriverQualificationServiceTests` 新增 2 项：已注销档案资格不通过；注销重建后资格使用新档案（不继承旧审核与证件）。
- [x] 3.3 `DriverAuditServiceTests` 新增 1 项：已注销待审核档案不出现在待审核列表且审核被拒绝。
- [x] 3.4 `FreightBrowseServiceTests` 新增 1 项：旧档案注销并重建后不继承原定向货源。
- [x] 3.5 `QuotationManagementServiceTests` / `FreightDealServiceTests` 各新增 1 项：注销重建后仍可查询旧档案下的本人报价/成交。
- [x] 3.6 受影响模块测试（司机模块）全部通过并通过全量集成测试。

## 4. 前端

- [x] 4.1 `DriverProfileView.vue`：注销态展示提示与「重新建立司机档案」入口（姓名对话框、调用创建接口、成功后刷新档案与审核历史）；注销态隐藏「修改姓名」；更新建立提示与注销确认文案。
- [x] 4.2 `DriverCertificatesView.vue`：注销态展示提示与前往司机档案入口，隐藏新增证件、修改、提交审核、换发操作。
- [x] 4.3 前端 `npx vue-tsc --noEmit` 0 错误，`npm run build` 成功。

## 5. 验证

- [x] 5.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 5.2 单元测试 130 / 130 通过；集成测试全量通过（含新增用例）。
- [x] 5.3 `openspec validate --all --strict` 通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
- [x] 5.4 容器重建（启动时自动应用新迁移 `20261231113100_DriverReregistration`），经 `http://localhost:8080` 完成端到端验证：建立档案 → 注销 → 重新建立（新档案 id 与 DriverNo 不同，旧档案保留）→ 资格判定使用新档案 → 数据库索引存在且旧档案可查询。

## 6. 文档

- [x] 6.1 新增 OpenSpec 变更 `driver-reregistration`（proposal / design / tasks / `driver-and-vehicle` spec delta：MODIFIED `REQ-DV-001` + ADDED `REQ-DV-027`）。
- [x] 6.2 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md`、数据库文档（约束差异）与项目日志。

## 7. 遗留

- 旧注销档案的历史证件与审核记录不在前端展示（仅存数据库并可通过本人按档案 ID 的接口查询）。
- 旧注销档案的车辆授权不迁移到新档案，需重新授权。
- 全部活跃 OpenSpec 变更的归档流程仍待集中执行。
