# Proposal: 修复证件照片上传后页面刷新与表单内容丢失

## Why

在身份证/驾驶证详情的更新表单中点击「人像面／国徽面」（或「正面／反面」）照片卡片上传时，系统选图面板关闭会触发页面重新进入，表现为整页刷新：页面回到「正在加载…」态、编辑态失效、已填写的证件号码与日期被清空、刚上传的照片被服务端旧 `fileId` 覆盖。此外 `wx.chooseMedia` 用户取消时上传 Promise 永不结束，`uploading` 状态永久为 true，后续点击上传无任何响应。

## What Changes

- `utils/upload.js`：`wx.chooseMedia` 失败（含用户取消）时明确 `reject` 并标记 `cancelled`，保证调用方的上传中状态能够复位；用户取消不弹出失败提示。
- `pages/driver/certificate-detail.js`：`onShow` 区分首次加载与重入，重入时不再整页切回加载态、不再复位编辑态与用户已填写／已上传内容；新增本地草稿（证件类型、号码、日期、正反面 `fileId`，1 小时有效期），页面重新载入后可恢复未提交内容，提交成功或取消编辑时清除。
- `pages/vehicle/certificates.js`、`pages/vehicle/detail.js`：`onShow` 同样区分首次加载与重入，避免选图后弹层表单被整页加载态覆盖。
- 纯前端行为修复，不改接口契约、提交字段与后端。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-026`、`REQ-MINI-027`）
- Affected code: `utils/upload.js`、`pages/driver/certificate-detail.js`、`pages/vehicle/certificates.js`、`pages/vehicle/detail.js`
