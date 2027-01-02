# tasks: vehicle-audit-auto-approve-toggle

## 1. 后端

- [x] 1.1 `SystemConfigurationReader` 新增 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 与 `VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED` 读取（缺省/禁用/取值非法按自动通过处理）
- [x] 1.2 `VehicleAuditService.SubmitAsync` 增加开关关闭自动通过分支（同事务置 Approved + 固定意见 + 审核人为空 + 审核记录 Approved/NormalUser）
- [x] 1.3 `VehicleCertificateService.SubmitAuditAsync` 增加开关关闭自动通过分支（置 Approved + 固定意见 + 审核人为空 + 审核时间）
- [x] 1.4 新增 `GetToggleStateAsync`、`AutoApprovePendingAsync` 服务方法与接口；`AuditLogCodes` 新增 `VEHICLE_AUDIT_AUTO_APPROVE`、`VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE`；控制器新增 `GET /api/vehicle-audits/toggle`、`POST /api/vehicle-audits/auto-approve-pending`、`GET /api/vehicle-certificates/toggle`、`POST /api/vehicle-certificates/auto-approve-pending`（`VEHICLE_AUDIT` 权限 + 开关互斥校验 + 批量审计留痕）

## 2. 测试

- [x] 2.1 集成测试：车辆资料开关关闭（默认无配置）提交自动通过、被拒绝车辆重新提交自动通过；车辆证件开关关闭提交自动通过、被拒绝证件重新提交自动通过
- [x] 2.2 集成测试：开关开启进入待审核；开关状态查询（含车辆证件待审核数量）；一键自动通过仅处理当前范围并写审计、开关开启 400、无权限 403 失败审计
- [x] 2.3 既有测试适配：默认自动通过改变「提交后待审核」用例前提，受影响用例显式开启对应 `*_MANUAL_AUDIT_ENABLED=true` 配置
- [x] 2.4 定向集成测试 42/42 通过（车辆审核 14 + 车辆证件审核 21 + 车辆证件开关 7）；全量集成测试 391/391 通过 0 失败 0 跳过（24m08s）；单元 134/134 通过；`dotnet build CityRelay.sln` 0 错误 0 警告

## 3. 前端

- [x] 3.1 `VehicleAuditPanel`、`VehicleCertificateAuditPanel`：开关状态加载、关闭时提示条 + 一键自动通过按钮（二次确认、成功提示数量并刷新）
- [x] 3.2 `AdminAuditView`：新增「审核开关」控制区（`SYSTEM_CONFIG_MANAGE` 可见），集中切换四个审核开关并展示当前状态，写入复用系统配置接口
- [x] 3.3 `VehicleDetailView`、`VehicleCertificatesView`：提交后自动通过提示
- [x] 3.4 `vue-tsc` 0 错误、`npm run build` 成功

## 4. 收尾

- [x] 4.1 容器重建与端到端验证（`dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish`、`npm run build`、`docker-compose build`、`docker-compose up -d` 重建后 `cityrelay-api`/`cityrelay-web` 均 healthy；真实容器 75/75 项断言通过：默认自动通过（车辆资料与车辆证件，固定意见/审核人空/审核记录/审核时间）→ 开关控制区同接口开启（toggle=true、提交进入待审核、pendingCount 准确）→ 开关开启时一键互斥 400 → 人工通过/拒绝及被拒修改重提 → 关闭后一键消化存量（车辆 1 条、证件 3 条含存量 2 条）与再次一键返回 0 → 被拒重提自动通过 → 审计 `VEHICLE_AUDIT_AUTO_APPROVE`/`VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE`/`ACCESS_DENIED` → 普通用户 403、未认证 401 → 前端构建产物含审核开关控制区与提示条文案；收尾两个配置置 `false` 保持默认自动通过）
- [x] 4.2 文档同步（README、AI_HANDOFF、已知限制）与 `openspec validate --all --strict`（34/34 通过）
