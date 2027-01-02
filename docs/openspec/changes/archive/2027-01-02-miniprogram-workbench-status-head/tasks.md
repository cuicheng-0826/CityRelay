# Tasks: 货主工作台「我的货源」按状态展示卡片头文案

## 1. 页面改造

- [x] 1.1 `pages/shipper/home.js`：去掉仅招募中过滤，展示全部状态货源并按状态优先级排序（`sortMyFreights`）
- [x] 1.2 `pages/shipper/home.js`：新增 `FREIGHT_HEAD_TEXTS` 状态映射，`buildRecruitCard` / `enrichRecruiting` 输出 `headText`
- [x] 1.3 `pages/shipper/home.wxml`：卡片头改为 `{{item.headText}}`，空态文案改为「暂无我的货源」

## 2. 验证

- [x] 2.1 `node --check home.js` 通过
- [x] 2.2 Node mock：全部状态展示、排序（招募中优先）、`headText` 映射（3/2/1/4/5）、详情补全与失败回退、报价分组仍仅活跃货源（3/4）、空态 empty 全部通过
- [x] 2.3 全量 WXML 事件处理器存在性校验 0 缺失
- [x] 2.4 Edge 预览核对五种状态卡片头文案与布局

## 3. OpenSpec 归档与文档

- [ ] 3.1 `openspec validate --all --strict` 通过后归档本变更
- [ ] 3.2 同步 AI_HANDOFF_PROMPT.md、README.md、08-已知限制与待验证事项.md 与工作日志
