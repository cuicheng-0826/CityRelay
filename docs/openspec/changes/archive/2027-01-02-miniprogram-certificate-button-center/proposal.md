# Proposal: 修复证件提交与更新按钮未居中

## Why

微信小程序 `<button>` 默认布局在不同基础库下可能导致「提交证件」「提交更新」「更新证件」按钮宽度收缩或内容偏移，身份证详情页与证件弹层的提交按钮未稳定水平／垂直居中，与效果图要求不一致。

## What Changes

- `app.wxss`：`.sheet-submit` 显式声明 `display: flex`、`align-items: center`、`justify-content: center`、`width: 100%`、`padding: 0`、左右 `margin: auto`、`box-sizing: border-box`、`text-align: center`，统一样式至全部弹层提交按钮。
- `pages/driver/certificate-detail.wxss`：`.action-btn`（「更新证件」）与 `.sheet-submit`（「提交证件／提交更新」）显式全宽 Flex 居中、胶囊圆角与加粗字重，并撤销依赖默认 `line-height` 的垂直对齐。
- `pages/vehicle/certificates.wxss`：`.submit-area .btn-primary`（「提交新证件」）同样显式全宽 Flex 居中。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-027`）
- Affected code: `app.wxss`、`pages/driver/certificate-detail.wxss`、`pages/vehicle/certificates.wxss`
- 纯样式修复，不改接口契约、页面逻辑与后端。
