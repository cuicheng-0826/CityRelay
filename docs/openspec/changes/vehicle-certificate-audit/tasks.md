# 任务清单

> 勾选状态以真实代码与实际执行的构建/测试结果为准。最近更新：2027-01-01。

## 1. 后端模型与接口

- [x] `VehicleCertificateModels` 新增 `ReviewVehicleCertificateRequest`、`PendingVehicleCertificateAuditItemDto`、`PendingVehicleCertificateAuditPageDto`。
- [x] `IVehicleCertificateService` 新增 `SubmitAuditAsync`、`ApproveAsync`、`RejectAsync`、`GetPendingPageAsync`。
- [x] `VehicleCertificateService` 构造注入 `AuditLogWriter`。

## 2. 后端服务与控制器

- [x] `SubmitAuditAsync`：`rowVersion` 8 字节校验；本人车辆归属（非本人 404）；历史版本、禁用/已注销车辆、非未提交/已拒绝状态拒绝；`rowVersion` 不一致 409；状态置待审核并清空审核信息。
- [x] `ApproveAsync` / `RejectAsync` / `ReviewAsync`：`VEHICLE_AUDIT` 权限校验（账户有效 + 权限码）；拒绝意见必填；仅当前版本且待审核可审；`rowVersion` 乐观并发；记录审核人、审核时间与审核意见。
- [x] `EnsureVehicleAuditPermissionAsync`：无权限写入 `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` 失败审计并抛 `UnauthorizedAccessException`。
- [x] `GetPendingPageAsync`：分页参数校验、权限校验、仅当前版本待审核、关联车辆信息投影、按 `UpdatedAt`/`Id` 升序。
- [x] `UpdateAsync` 拒绝后修改分支清空 `AuditRemark`、`AuditedByUserId`、`AuditedAt`。
- [x] 新增 `VehicleCertificateController`（`api/vehicle-certificates`）：新增、修改、换发、提交审核、待审核分页、通过、拒绝、详情、按车辆查询全部版本。
- [x] `RbacRules` 中 `VEHICLE_AUDIT` 权限说明补充车辆证件审核（不新增权限码）。
- [x] `dotnet build src/CityRelay.WebApi/CityRelay.WebApi.csproj`：0 错误 0 警告。

## 3. 前端

- [x] `types/enums.ts` 新增 `VehicleCertificateStatus` 与 `VehicleCertificateStatusLabels`。
- [x] `types/models.ts` 新增车辆证件 DTO、请求与待审核分页类型。
- [x] `api/index.ts` 新增车辆证件管理、提交审核、待审核分页、通过、拒绝 API 函数。
- [x] 新增 `views/admin/VehicleCertificateAuditPanel.vue`（待审核分页、通过/拒绝弹窗、拒绝必填审核意见、携带 `rowVersion`）。
- [x] `views/admin/AdminAuditView.vue` 新增「车辆证件审核」标签页（`VEHICLE_AUDIT`）。
- [x] `npx vue-tsc --noEmit -p tsconfig.json`：0 错误。
- [x] 新增 `views/vehicle/VehicleCertificatesView.vue`（车主端车辆证件管理页，参照 `DriverCertificatesView.vue`）：选择所属车辆、证件列表与版本/状态展示、新增/修改/换发弹窗（复用 `FileUploadField` 上传证件照）、提交审核确认、禁用/注销车辆收敛维护入口并提示、无车辆引导创建。
- [x] `router/index.ts` 注册 `vehicles/certificates` 路由；`layouts/AppLayout.vue` 新增「车辆证件」菜单项与高亮。
- [x] `npx vue-tsc --noEmit -p tsconfig.json`：0 错误（含车主端页面，15.1s）。
- [x] `npm run build`：成功（首轮 11.69s；含车主端页面复跑 12.79s，产物 `VehicleCertificatesView-*.js`）。

## 4. 测试

- [x] 新增 `VehicleCertificateAuditTests` 集成测试 21 项（提交审核、通过/拒绝、权限拒绝与失败审计、并发、历史版本、禁用车辆、非本人、证件不存在、拒绝后修改清空审核字段、待审核分页、分页参数校验）。
- [x] `VehicleCertificateServiceTests.CreateService` 注入 `AuditLogWriter`。
- [x] 车辆证件定向集成测试：73/73 通过（原有 52 + 新增 21）。
- [x] `CityRelay.UnitTests`：134/134 通过。
- [x] 全量集成测试通过（`--settings src/CityRelay.IntegrationTests/.runsettings`）：350/350 通过，0 失败 0 跳过（首轮 21m1s、最终二进制复跑 20m39s；较上轮 329 新增 21 项）。
- [x] `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告（46.89s）。
- [x] `dotnet ef migrations has-pending-model-changes` 无待变更（输出 `No changes have been made to the model since the last migration.`）。

## 5. 容器与端到端验证

- [x] `dotnet publish` + `docker-compose build` 重建镜像（`cityrelay-api:local`、`cityrelay-web:local` 均构建成功，38.6s）。
- [x] `docker-compose up -d` 启动容器并确认 `cityrelay-api`、`cityrelay-web` 健康（均 `healthy`；`GET /health` 200、`/` 200、`/admin/audits` 200、未认证 `GET /api/vehicle-certificates/pending` 401；启动日志「No migrations were applied. The database is already up to date.」）。
- [x] 车主端页面闭环端到端验证（真实容器）：车主经页面接口（创建证件 → 提交审核）后，后台「车辆证件审核」标签页可查询到该证件；容器重建后 `/vehicles/certificates` 路由 200、产物含车主端页面 chunk。
- [x] 端到端验证（真实容器，脚本 46/46 项通过）：车主创建车辆与车辆证件、提交审核；管理员（`VEHICLE_AUDIT`）查询待审核列表、审核通过/拒绝、拒绝未填意见 400、无权限账号 403、越权 404、历史版本拒绝、被拒绝后修改清空审核字段、并发 `rowVersion` 409；另覆盖换发新版本、不存在证件 404、分页参数 400、禁用车辆拒绝提交/新增。

## 6. OpenSpec 与文档

- [x] 新增 `docs/openspec/changes/vehicle-certificate-audit/`（proposal、design、tasks、spec delta：MODIFIED `REQ-DV-009`；ADDED `REQ-DV-031`、`REQ-DV-032`、`REQ-ADMIN-FE-013`）。
- [x] `openspec validate --all --strict` 全部通过（29 passed, 0 failed：9 个基线 spec + 20 个活跃变更）。
- [x] 更新 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md`、`.workbuddy/memory/2027-01-01.md`。
- [x] 清理本轮临时文件（`.workbuddy/tmp/e2e-vcert-audit.py`、`vcert-tests.log`、`integration-full-vcert.log`）。
