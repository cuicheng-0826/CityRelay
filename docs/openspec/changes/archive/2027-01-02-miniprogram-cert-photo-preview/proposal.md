# Proposal: 微信小程序证件照片上传后回显（车辆证件编辑位统一）

## Why

小程序证件提交/更新表单的「+」号上传卡片在上传成功后仅把辅助文字改为「已上传 · 点击替换」，既不展示刚上传的图片，也不展示更新前已存在的证件照片。司机无法确认上传的是哪张图片、是否选错正反面，只能在提交后由审核环节发现问题。

驾驶证详情页（`pages/driver/certificate-detail`）已在本轮先行修复为上传后回显缩略图；车辆详情弹层（`pages/vehicle/detail`）与车辆证件页弹层（`pages/vehicle/certificates`）仍是纯文字占位，需要统一为同一交互口径，并同步到 OpenSpec 基线。

## What Changes

- 统一证件提交/更新表单（司机证件详情页、车辆详情弹层、车辆证件页弹层）的照片回显行为：
  - 本次新上传：使用 `utils/upload.js` 返回的本地临时路径 `localPath` 立即回显缩略图并叠加「点击替换」角标。
  - 既有照片（更新证件）或重新载入后的草稿照片：通过带 `Authorization: Bearer` 头的请求头下载 `GET /api/files/{fileId}/content` 到临时路径后回显，不直接拼接文件内容地址。
  - 回显未完成或失败时保留原「+」号/「已上传 · 点击替换」文字占位，不影响替换与提交；提交仍沿用既有 `frontFileId` / `backFileId` 契约。
- `pages/vehicle/detail.js` / `.wxml` / `.wxss` 与 `pages/vehicle/certificates.js` / `.wxml` / `.wxss`：新增 `formFrontPath` / `formBackPath` 与 `loadFormPhoto`，打开更新表单时回显当前版本正反面照片，打开新建表单时清空回显状态。
- `app.wxss`：补充上传框 `position: relative; overflow: hidden` 与共用缩略图/角标样式 `.upload-plus-img`、`.upload-plus-badge`。
- 携带已在工作区完成的司机证件详情页回显改动（`utils/upload.js`、`pages/driver/certificate-detail.*`）一并纳入本次 OpenSpec 变更记录。
- 不改后端代码、接口契约与数据库结构，不新增图片资源。

## Scope

- 包含：司机证件详情页、车辆详情弹层、车辆证件页弹层三处证件提交/更新表单的照片缩略图回显；回显加载失败的占位回退；相关 OpenSpec 基线更新（`REQ-MINI-023`、`REQ-MINI-026`）。
- 不包含：车辆基本信息编辑页、司机档案、头像、货源发布附件；新增图片裁剪/压缩/删除能力；证件列表信息卡的照片预览；后端文件接口或权限调整。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-023`、MODIFIED `REQ-MINI-026`）
- Affected code: `utils/upload.js`、`pages/driver/certificate-detail.js` / `.wxml` / `.wxss`、`pages/vehicle/detail.js` / `.wxml`、`pages/vehicle/certificates.js` / `.wxml`、`app.wxss`
- 无数据库、后端接口与部署变更。
