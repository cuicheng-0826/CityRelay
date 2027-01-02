# Tasks: 发布货源步骤操作栏透明背景

## 1. 页面清理与样式

- [x] 1.1 `publish.wxml`：移除 `custom-tabbar`（用户已处理）与根节点 `has-tabbar` 类
- [x] 1.2 `publish.json`：清理 `custom-tabbar` 组件注册
- [x] 1.3 `publish.wxss`：`.submit-area` 透明背景（去白底/边框/阴影），`bottom: calc(24rpx + env(safe-area-inset-bottom))`
- [x] 1.4 `publish.wxss`：`.page` 底部留白调整 `calc(200rpx + env(safe-area-inset-bottom))`

## 2. 验证

- [x] 2.1 JSON 严格解析、`node --check`、全量 WXML 事件处理器校验通过；发布页无 `tabbar`/`has-tabbar` 残留
- [x] 2.2 Edge 预览核对：操作栏透明背景、按钮不贴屏幕底边、滚动内容不被遮挡

## 3. OpenSpec 归档与文档

- [ ] 3.1 `openspec validate --all --strict` 通过后归档本变更
- [ ] 3.2 同步 AI_HANDOFF_PROMPT.md、README.md、08-已知限制与待验证事项.md 与工作日志
