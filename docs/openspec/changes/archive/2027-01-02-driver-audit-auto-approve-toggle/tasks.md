# tasks: driver-audit-auto-approve-toggle

## 1. 后端

- [x] 1.1 新增 `SystemConfigurationReader`：按 design 1.2 规则读取 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`，缺省（配置缺失/禁用/取值非法）按自动通过处理
- [x] 1.2 `DriverAuditService.SubmitAsync` 增加开关关闭自动通过分支（同事务写 Approved + 固定意见 + 审核人为空的审核记录）
- [x] 1.3 新增 `GetToggleStateAsync`、`AutoApprovePendingAsync` 服务方法与 `IDriverAuditService` 接口；控制器新增 `GET /api/admin/driver-audit/toggle` 与 `POST /api/admin/driver-audit/auto-approve-pending`（`DRIVER_AUDIT` 权限 + 一键操作开关互斥校验 + 批量审计留痕）

## 2. 测试

- [x] 2.1 集成测试：开关关闭提交自动通过（状态、固定意见、审核人空、审核记录 Approved/NormalUser、资格即时满足）；被拒绝档案重新提交同样自动通过
- [x] 2.2 集成测试：开关开启走人工待审核流程；缺省（无配置）自动通过；一键端点开关互斥 400、无权限 403、注销档案不处理
- [x] 2.3 既有测试适配：默认自动通过改变「提交后人工审核」用例的前提，受影响用例显式创建 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED=true` 配置或调整断言
- [x] 2.4 全量回归（单元 + 集成）与构建 0 错误

## 3. 前端

- [x] 3.1 `DriverAuditPanel`：开关状态加载、关闭时提示条 + 「一键自动通过全部待审核」按钮（二次确认、成功提示数量）
- [x] 3.2 `vue-tsc` 0 错误、`npm run build` 成功

## 4. 收尾

- [x] 4.1 容器重建与端到端验证（真实容器：创建开关配置 → 关闭提交自动通过 → 一键消化存量 → 开启恢复人工流程）
- [x] 4.2 文档同步（README、AI_HANDOFF、已知限制）与 `openspec validate --all --strict`
