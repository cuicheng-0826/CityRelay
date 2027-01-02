# tasks: miniprogram-my-freight-card

## 1. 实现

- [x] 1.1 新增 `utils/freight-card.js`：`formatCardAmount`、`buildLoadingText`、`buildSpecText`、`buildCardView`、`enrichFreightCards`（逐条静默详情补全并回传 `rowVersion`）
- [x] 1.2 `pages/shipper/home.js` 改为复用 `utils/freight-card.js`，保持招募卡片输出不变
- [x] 1.3 `pages/freight/mine.js` 保留列表回退字段，逐条详情静默补全卡片字段并缓存 `rowVersion`，`changeStatus` 优先使用缓存令牌、缺失时兜底读取详情
- [x] 1.4 `pages/freight/mine.wxml` 按招募卡片口径重排卡片（标题与状态标签、路线、规格、期望运价 | 装货时间、编号与审核状态标签、操作按钮）
- [x] 1.5 `pages/freight/mine.wxss` 对齐招募卡片样式数值并保留操作区样式

## 2. 验证

- [x] 2.1 `node --check` 校验 `utils/freight-card.js`、`pages/shipper/home.js`、`pages/freight/mine.js`；全量小程序 JS/JSON 与 WXML 事件处理器校验通过
- [x] 2.2 Node mock 验证 `buildCardView` 与招募卡片输出一致；验证我的货源列表详情补全、详情失败回退、`rowVersion` 缓存复用与兜底
- [x] 2.3 Edge 渲染卡片预览并与招募卡片样式核对
- [x] 2.4 `openspec validate --all --strict` 通过

## 3. 文档

- [x] 3.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
