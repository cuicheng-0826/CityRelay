# tasks: driver-certificate-audit-auto-approve-toggle

## 1. 后端

- [x] 1.1 `SystemConfigurationReader` 新增 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED` 读取（缺省/禁用/取值非法按自动通过处理）
- [x] 1.2 `DriverCertificateService.SubmitAuditAsync` 增加开关关闭自动通过分支（同事务置 Approved + 固定意见 + 审核人为空）
- [x] 1.3 新增 `GetToggleStateAsync`（含当前待审核数量）、`AutoApprovePendingAsync` 服务方法与 `IDriverCertificateService` 接口；`AuditLogCodes` 新增 `DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE`；控制器新增 `GET /api/driver-certificates/toggle` 与 `POST /api/driver-certificates/auto-approve-pending`（`DRIVER_AUDIT` 权限 + 一键操作开关互斥校验 + 批量审计留痕）

## 2. 测试

- [x] 2.1 集成测试：开关关闭（默认无配置）提交自动通过（状态、固定意见、审核人空、审核时间非空）；被拒绝证件重新提交同样自动通过
- [x] 2.2 集成测试：开关开启走人工待审核流程；缺省（无配置）/禁用/非法值自动通过；开关状态查询（含待审核数量）；一键自动通过仅处理当前版本待审核并写审计、开关开启 400、无权限 403
- [x] 2.3 既有测试适配：默认自动通过改变「提交后待审核」用例前提，受影响用例显式播种 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED=true` 配置
- [x] 2.4 全量回归（单元 + 集成）与构建 0 错误

## 3. 前端

- [x] 3.1 `DriverCertificateAuditPanel`：开关状态加载、关闭时提示条 + 「一键自动通过全部待审核」按钮（二次确认、成功提示数量并刷新）；司机端 `DriverCertificatesView` 提交后自动通过提示
- [x] 3.2 `vue-tsc` 0 错误、`npm run build` 成功

## 4. 收尾

- [x] 4.1 容器重建与端到端验证（真实容器：默认自动通过 → 创建开关配置开启进入待审核 → 一键互斥 400 → 关闭后一键消化存量 → 禁用配置回退自动通过 → 无权限 403）
- [x] 4.2 文档同步（README、AI_HANDOFF、已知限制）与 `openspec validate --all --strict`
