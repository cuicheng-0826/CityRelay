# Proposal: 身份证详情页按效果图展示双联照片与大图预览

## Why

「我的证件」分类卡已按效果图重构并可跳转证件详情，但 `pages/driver/certificate-detail` 仍以文字标签「正面：已上传／未上传」呈现照片，无法查看真实证件影像，与身份证详情效果图（人像面／国徽面双联照片卡、点击查看大图、业务编号一键复制、蓝色导航栏与底部保密提示）存在明显差距。

## What Changes

- 重构 `pages/driver/certificate-detail.{js,wxml,wxss,json}`：蓝色渐变头部与蓝色导航栏、审核提示条、白色主卡、双联照片卡、四项业务信息、蓝色胶囊「更新证件」按钮与底部保密提示。
- 通过 `wx.downloadFile` 携带 `Authorization: Bearer` 调用 `GET /api/files/{fileId}/content`，将已上传正反面照片下载到临时路径并用 `<image>` 展示；点击照片调用 `wx.previewImage` 查看大图，未上传显示 `+` 号占位并点击进入更新态，下载失败支持点击重试。
- 身份证类型照片卡标题使用「人像面／国徽面」，驾驶证与从业资格证使用「正面／反面」；业务编号增加一键复制（`wx.setClipboardData`）。
- 更新态与新建态保留 `REQ-MINI-026` 的 `+` 号上传占位、字段校验与 `certificatesDirty` 刷新链路，不改后端契约与 R3.1 建库脚本。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-027`）
- Affected code: `src/cityrelay-miniprogram/pages/driver/certificate-detail.{js,wxml,wxss,json}`
- 复用既有 `GET /api/files/{fileId}/content` 鉴权下载端点，无后端改动、无新增图片文件。
