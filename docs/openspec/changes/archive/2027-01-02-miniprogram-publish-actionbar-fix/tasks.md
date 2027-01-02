# Tasks: 修复发布货源步骤操作栏遮挡

## 1. 样式修复

- [x] 1.1 `pages/publish/publish.wxss`：`.submit-area` 固定吸底（悬浮于底部导航上方，白底 + 上边框 + 阴影，z-index 90）
- [x] 1.2 `pages/publish/publish.wxss`：`.page` 底部留白加大为 `calc(300rpx + env(safe-area-inset-bottom))`

## 2. 验证

- [x] 2.1 Edge 预览核对吸底操作栏位于底部导航上方、按钮完整可见
- [x] 2.2 确认 WXML/JS 无需改动（按钮与事件本就存在，纯样式缺陷）

## 3. OpenSpec 归档与文档

- [ ] 3.1 `openspec validate --all --strict` 通过后归档本变更
- [ ] 3.2 同步 AI_HANDOFF_PROMPT.md、README.md、08-已知限制与待验证事项.md 与工作日志
