# Tasks

- [x] 定位根因：后端 `POST /api/driver-certificates/{id}/audit` 已存在，Web 端已在用，小程序从未调用，证件创建/更新后状态恒为「未提交」
- [x] `utils/api.js` 新增 `submitDriverCertificateAuditApi`，按 Web 端契约以 Base64 查询参数传递 `rowVersion`
- [x] `pages/driver/certificate-detail.js` 新增 `canSubmitAudit`/`submittingAudit` 状态与 `sendAudit`，抽离 `loadDetail` 供送审成功后刷新状态与 `rowVersion`
- [x] `pages/driver/certificate-detail.wxml`/`.wxss` 底部固定栏并排展示「提交审核」（次要主操作）与「更新证件」（主操作），送审成功后按钮隐藏
- [x] 验证：全量 38 JS / 31 JSON / 26 WXML / 38 精灵图标静态校验 0 错误；Node mock 36 项断言（5 类状态可见性、送审契约、成功隐藏、失败复位、防重复点击、重入不丢表单）全部通过；容器端到端 9 步实跑通过（送审 204、状态 1→3、rowVersion 刷新、重复送审 400）
- [x] OpenSpec 严格校验并归档（MODIFIED `REQ-MINI-027`，正文 491/500 字符，10 个既有场景全保留），同步 README、交接提示、已知限制与工作日志
