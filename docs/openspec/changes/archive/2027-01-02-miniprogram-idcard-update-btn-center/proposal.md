# Proposal: 修复身份证详情查看态「更新证件」按钮未居中

## Why

固定底部操作栏在更新态将按钮置于 `.bottom-actions` Flex 容器内，因此「取消 / 提交更新」全宽居中；查看态的「更新证件」按钮曾是 `.bottom-bar` 直接子元素，`.bottom-bar` 为块级容器导致 `flex: 1` 失效，按钮收缩并靠左显示，与更新态样式不一致且不符合居中要求。

## What Changes

- `pages/driver/certificate-detail.wxml`：固定底部操作栏内始终渲染 `.bottom-actions` Flex 容器，将查看态「更新证件」、首次提交态「提交证件」与更新态「取消 + 提交更新」统一纳入。
- `pages/driver/certificate-detail.wxss`：`.bottom-btn` 改为 `flex: 1 1 0` 与 `width: 100%` 组合，`.bottom-btn-full` / `.bottom-btn-primary` 显式 `flex-basis: 0`，避免小程序 `<button>` 默认宽度导致收缩或偏移；保留全宽 Flex 双轴居中、88rpx 高与 44rpx 胶囊圆角。
- 纯前端样式与结构修复，不改接口契约、提交逻辑与后端。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-027`）
- Affected code: `pages/driver/certificate-detail.wxml`、`pages/driver/certificate-detail.wxss`
