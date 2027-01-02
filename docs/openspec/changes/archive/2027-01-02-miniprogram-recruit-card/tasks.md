# tasks: miniprogram-recruit-card

## 1. 实现

- [x] 1.1 `pages/shipper/home.wxml` 用招募卡片替换原键值行卡片：头部标题、两条分隔线、路线行、规格行、底部「期望运价 | 装货时间」行
- [x] 1.2 `pages/shipper/home.wxss` 新增白色圆角卡片样式（头部小字、路线粗体 + 蓝色箭头、规格与底部小字、竖线分隔）并移除旧卡片样式
- [x] 1.3 `pages/shipper/home.js` 新增 `enrichRecruiting` / `buildRecruitCard` 与金额、装货时间格式化：逐条静默请求详情补全区县、重量、体积、车型、装货开始时间，失败回退列表字段
- [x] 1.4 `utils/regions.js` `cityNameOf` 兼容 4 位短码并将直辖市/省直辖市占位名回退省级名称；`utils/api.js` `getFreightDetailApi` 支持 `silent`

## 2. 验证

- [x] 2.1 `node --check` 校验 `home.js`、`regions.js`、`api.js`；WXML 事件处理器与 JSON 校验通过
- [x] 2.2 Node mock 验证 `buildRecruitCard` 输出（完整字段、缺省字段、明日/跨日时间、面议与千分位金额）与 `cityNameOf` 短码/直辖市回退
- [x] 2.3 Edge 渲染卡片预览并与参考截图核对（路线、规格、底部单行）
- [x] 2.4 `openspec validate --all --strict` 通过

## 3. 文档

- [x] 3.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
