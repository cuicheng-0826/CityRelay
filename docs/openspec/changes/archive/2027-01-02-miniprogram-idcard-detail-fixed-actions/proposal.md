# Proposal: 身份证详情按效果图优化并固定底部操作栏

## Why

`pages/driver/certificate-detail` 的提交/更新按钮此前位于表单卡片内部，随页面滚动而移动，与效果图「按钮悬浮在最底部、不随页面滑动」不一致；更新表单的提示条图标、双联照片卡底色、日期选择日历标记与必填项间距亦需对齐效果图。

## What Changes

- `pages/driver/certificate-detail.wxml`：新增固定在视口底部的 `.bottom-bar`，按查看态／更新态／首次提交态分别渲染「更新证件」「取消 + 提交更新」或「提交证件」；表单提示条补盾牌图标，日期选择器补纯样式日历标记。
- `pages/driver/certificate-detail.wxss`：`.bottom-bar` 使用 `position: fixed` 悬浮底部并含安全区留白；按钮显式 Flex 双轴居中与胶囊圆角；页面增加底部留白避免遮挡；双联「+」上传卡与必填表单按效果图调整间距和配色。
- 保持 `utils/icons.js` 与单张 `sprite.png` 不变，不新增图片文件；不改后端与接口契约。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-027`）
- Affected code: `pages/driver/certificate-detail.wxml`、`pages/driver/certificate-detail.wxss`
- 纯前端布局与样式优化，保留查看态、更新态、鉴权照片加载、大图预览与提交刷新全链路。
