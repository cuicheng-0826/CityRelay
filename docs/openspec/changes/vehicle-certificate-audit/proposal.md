# 车辆证件审核链路与管理端后台审核

## 1. 变更背景

R3.1 基线与 `driver-and-vehicle` 规范要求车辆证件版本化、加密存储并参与业务资格判定，
但首版实现只完成了车辆证件服务层的新增、修改、换发与查询：

1. `VehicleCertificateService` 没有提交审核、审核通过、审核拒绝与待审核分页能力，
   `IVehicleCertificateService` 也未定义审核方法。
2. 没有对外 HTTP 接口（无 `VehicleCertificateController`），车主无法提交车辆证件审核，
   也无法查询本人车辆证件。
3. 管理端后台审核管理只有车辆资料审核与司机资料审核两个标签页，
   没有车辆证件审核入口。
4. 车辆证件被拒绝后修改只把状态重置为未提交，未清空上一次审核意见、审核人与审核时间，
   与司机证件 `DriverCertificateService.UpdateAsync` 的行为不一致。

司机证件已具备完整的审核链路（提交审核、通过/拒绝、`DRIVER_AUDIT` 权限与失败审计），
本次为车辆证件补齐同等能力，并在管理端后台提供审核页面，权限沿用 `VEHICLE_AUDIT`
（与车辆资料审核一致）。

## 2. 变更目标

1. 后端 `VehicleCertificateService` / `IVehicleCertificateService` 增加
   `SubmitAuditAsync`、`ApproveAsync`、`RejectAsync`、`GetPendingPageAsync`；
   审核要求操作人账户正常且持有 `VEHICLE_AUDIT` 权限，无权限时写入失败审计并拒绝（403）。
2. 新增 `VehicleCertificateController`（路由 `api/vehicle-certificates`），
   提供新增、修改、换发、提交审核、待审核分页、通过、拒绝、详情与按车辆查询全部版本端点。
3. 被拒绝的车辆证件修改后清空审核意见、审核人与审核时间（与司机证件一致）。
4. 前端补充车辆证件类型、API 函数与 `VehicleCertificateAuditPanel.vue`，
   并在 `AdminAuditView.vue` 增加「车辆证件审核」标签页（`VEHICLE_AUDIT`）。
5. 车主端新增「车辆证件」管理页面（证件列表、新增/修改/换发、提交审核、状态标识与异常提示），
   与司机证件页同构，形成车主录入 → 后台审核的业务闭环。
6. 新增车辆证件审核集成测试、端到端验证与 OpenSpec 规范变更，同步项目文档。

## 3. 范围

### 包含

- 后端：`VehicleCertificateModels` 新增 `ReviewVehicleCertificateRequest`、
  `PendingVehicleCertificateAuditItemDto`、`PendingVehicleCertificateAuditPageDto`。
- 后端：`VehicleCertificateService` 构造注入 `AuditLogWriter`，新增审核相关方法与
  `EnsureVehicleAuditPermissionAsync`；`UpdateAsync` 拒绝分支增加清空审核字段。
- 后端：`VehicleCertificateController`（`api/vehicle-certificates`）。
- 前端：`types/enums.ts` 新增 `VehicleCertificateStatus` 与标签；
  `types/models.ts` 新增车辆证件 DTO/请求与待审核分页类型；
  `api/index.ts` 新增车辆证件管理与审核 API 函数。
- 前端：`views/admin/VehicleCertificateAuditPanel.vue`；
  `views/admin/AdminAuditView.vue` 新增「车辆证件审核」标签页。
- 前端：`views/vehicle/VehicleCertificatesView.vue`（车主端车辆证件管理页，
  参照 `DriverCertificatesView.vue` 的结构与交互）、路由 `vehicles/certificates` 与侧边栏「车辆证件」入口。
- 测试：新增 `VehicleCertificateAuditTests` 集成测试 21 项，更新既有
  `VehicleCertificateServiceTests` 服务构造辅助；单元测试与全量集成回归。
- 文档：OpenSpec 变更 `vehicle-certificate-audit`、README、AI_HANDOFF_PROMPT、
  已知限制与项目日志。

### 不包含

- 不修改数据库结构、不新增 EF 迁移（`VehicleCertificates` 表已有
  `CertificateStatus`、`AuditedByUserId`、`AuditedAt`、`AuditRemark`、`RowVersion` 字段）；
- 不新增或删除权限码（车辆证件审核复用 `VEHICLE_AUDIT`）；
- 不调整司机证件审核逻辑及其现有后端端点；
- 不改动车辆证件在报价资格判定中的既有规则（仅审核通过且在有效期内的当前版本有效）。

## 4. 验收标准

1. 车主可在「车辆证件」页面登记证件并提交审核（或调用 `POST /api/vehicle-certificates/{certificateId}/audit`），
   未提交/已拒绝的当前版本可提交，待审核、已通过、历史版本、禁用或已注销车辆拒绝提交。
2. 持有 `VEHICLE_AUDIT` 的审核人可在后台「车辆证件审核」标签页查看待审核车辆证件，
   执行通过或拒绝；拒绝必须填写审核意见；无权限账号调用审核端点返回 403 并写入
   `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` 失败审计。
3. 被拒绝的车辆证件修改后回到未提交并清空审核意见、审核人与审核时间。
4. 审核通过/拒绝记录审核人、审核时间与审核意见，并校验证件处于待审核状态与 `rowVersion` 一致。
5. `dotnet build`、单元测试、车辆证件定向集成测试、全量集成测试、
   `vue-tsc`、`npm run build`、`has-pending-model-changes` 与
   `openspec validate --all --strict` 全部通过；容器重建后 E2E 覆盖完整链路。
