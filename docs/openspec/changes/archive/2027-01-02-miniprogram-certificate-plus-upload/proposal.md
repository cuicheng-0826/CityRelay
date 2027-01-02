# Proposal: 证件正面与反面照片改用 + 号上传占位

## Why

司机证件更新弹层中「已上传正面（保留）」「已上传反面（保留）」蓝框按钮占用视觉且表达不清。按用户要求，身份证等证件信息中的正面与反面照片统一改为 + 号上传占位卡片。

## What Changes

- 在 `app.wxss` 新增共用 `.upload-plus-box` 等样式：虚线边框 + 大号「+」主视觉 + 辅助状态小字；已上传时绿色边框与「已上传 · 点击替换」提示。
- `pages/driver/certificates.wxml`、`pages/vehicle/certificates.wxml`、`pages/vehicle/detail.wxml` 的正反面照片控件统一替换为 + 号占位卡片，点击分别触发 `chooseFront` / `chooseBack`。
- 三个页面 JS 的 `chooseFront` / `chooseBack` 增加上传中防重复点击；移除三份页面 wxss 中不再使用的 `.upload-btn`。
- ADDED `REQ-MINI-026`。

## Impact

- 仅调整前端表单视觉与上传防抖；上传类别（司机 2 / 车辆 3）、保留既有 `frontFileId` / `backFileId` 的提交语义与后端接口均保持不变。
