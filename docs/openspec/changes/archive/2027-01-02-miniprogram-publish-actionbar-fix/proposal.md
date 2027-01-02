# 修复：发布货源步骤操作栏被底部导航遮挡

## 1. 背景

归档变更 `2027-01-02-miniprogram-publish-wizard` 后真机走查发现：步骤操作栏（「上一步 / 保存并下一步 / 保存草稿 / 确认并自行上架」）位于页面文档流末尾。`pages/publish/publish.wxss` 中 `.page { padding-bottom: 60rpx }` 覆盖了 `app.wxss` 中 `.has-tabbar` 的 160rpx 底部留白，而自绘底部导航为 `position: fixed`（约 104rpx + 安全区高度），导致步骤 1 填写完成后「保存并下一步」按钮被底部导航遮挡、不可见也不可点。

## 2. 变更内容

1. `pages/publish/publish.wxss`：`.submit-area` 改为 `position: fixed` 吸底，悬浮于底部导航上方（`bottom: calc(104rpx + env(safe-area-inset-bottom))`），白底、上边框与浅色阴影，`z-index: 90`（低于底部导航 100）；`.page` 底部留白加大为 `calc(300rpx + env(safe-area-inset-bottom))`，避免内容被吸底操作栏与底部导航遮挡。
2. OpenSpec：MODIFIED `REQ-MINI-018`，补充「步骤操作栏固定吸底、任一步骤无需滚动即可见、页面预留底部空间」的约束与场景。

## 3. 范围

- 包含：`src/cityrelay-miniprogram/pages/publish/publish.wxss`；`miniprogram-client` MODIFIED `REQ-MINI-018`。
- 不包含：发布流程逻辑、步骤校验、草稿与提交行为（均不变）。
