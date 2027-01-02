# Proposal: 证件待提交时支持提交审核

## Why

后端早已提供司机证件送审接口 `POST /api/driver-certificates/{id}/audit`（Web 端「我的证件」已在使用），但微信小程序从未调用：证件创建与更新只落库，`CertificateStatus` 永远停留在 `NotSubmitted`（未提交），司机缺少送审入口，证件无法进入审核流转，只能通过后台人工处理。

同时证件详情页底部仅提供「更新证件」，未提交状态的证件缺少明确的送审动作入口。

## What Changes

- `utils/api.js`：新增 `submitDriverCertificateAuditApi(certificateId, rowVersion)`，按 Web 端契约以 Base64 查询参数传递 `rowVersion`，服务端做乐观并发校验。
- `pages/driver/certificate-detail.js`：新增 `canSubmitAudit` / `submittingAudit` 状态字段与 `sendAudit` 方法；仅「未提交」状态的当前版本可送审；抽离 `loadDetail` 供送审成功后重新拉取证件列表，刷新状态与 `rowVersion`。
- `pages/driver/certificate-detail.wxml` / `.wxss`：底部固定操作栏在查看态且证件可送审时，并排展示「提交审核」（次要主操作）与「更新证件」（主操作）；送审成功后「提交审核」按钮隐藏。
- 复用既有后端接口与状态机，不改后端代码、接口契约与数据库结构。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-027`）
- Affected code: `utils/api.js`、`pages/driver/certificate-detail.js`、`pages/driver/certificate-detail.wxml`、`pages/driver/certificate-detail.wxss`
