# 任务：报价资格反馈与司机证件老版本自动作废

## 1. 后端：报价资格反馈

- [x] 1.1 `DriverQualificationCheckDto` 增加 `Guidance` 字段；`DriverQualificationService` 按 design.md 1.3 映射表填充每项未满足原因与指引。
- [x] 1.2 `QuotationManagementService` 报价被拒时错误消息聚合全部失败项名称与指引摘要。
- [x] 1.3 车辆、授权、货源维度失败项的消息与指引与 design.md 映射表一致。

## 2. 后端：老版本自动作废

- [x] 2.1 `DriverCertificateService.CreateNewVersionAsync`：原版本待审核时置为已拒绝，写入固定文案「提交新版本，老版本自动作废」，`AuditedByUserId=null`、`AuditedAt=换发时间`，与 `IsCurrent=false` 同事务。
- [x] 2.2 原版本已通过/已过期时保持状态与审核记录不变。

## 3. 测试

- [x] 3.1 集成测试：报价资格接口返回 Guidance；提交被拒消息聚合失败项与指引。
- [x] 3.2 集成测试：待审核换发后老版本状态/意见/审核人/时间断言；已通过换发后老版本不变；作废后后台待审核列表不含该记录。
- [x] 3.3 全量单元与集成测试回归、`dotnet build` 0 错误。

## 4. 前端

- [x] 4.1 `FreightBrowseDetailView`：进入页面静默加载资格；不满足时提交入口置灰并展示首要失败项；点击提交弹出「报价条件明细」对话框（逐项原因 + 指引，指引渲染为页面路由链接），不发送报价请求；后端拒绝兜底 toast。
- [x] 4.2 证件 30 天内到期非阻断提醒文案。
- [x] 4.3 司机端证件页与后台 `DriverCertificateAuditPanel`：审核人为空时显示「系统自动」；作废记录按已拒绝正常展示。
- [x] 4.4 `vue-tsc`、`npm run build` 通过。

## 5. 数据与文档

- [x] 5.1 存量核对：`IsCurrent=0 AND CertificateStatus=2` 的司机证件卡单一次性收敛为已拒绝 + 固定文案（核对结果记录到日志）。
- [x] 5.2 容器重建与端到端验证；README、AI_HANDOFF_PROMPT、已知限制文档同步（移除「历史版本永久卡住待审核」限制登记）。
- [x] 5.3 `openspec validate --all --strict` 通过；变更实施完成后归档。
