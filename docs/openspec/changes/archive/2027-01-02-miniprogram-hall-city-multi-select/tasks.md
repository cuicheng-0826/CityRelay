# Tasks

- [x] `pages/index/index.wxml`：城市选择改为点击唤起多选弹层（勾选列表、清空、确定(n)、遮罩关闭）；提示行与底部提示改为多选文案
- [x] `pages/index/index.wxss`：新增 `.city-mask`、`.city-sheet`、`.city-option`、`.city-option-active`、勾选圆点与底部按钮样式
- [x] `pages/index/index.js`：`originCityCodes`/`destCityCodes` 多选状态与文案、弹层开关/勾选/清空/确认处理器；按城市（及两端城市组合）拆分 `GET /api/freight-browse` 请求、合并去重排序、分页缓存与 `totalCount` 求和；省份变更与清除同步重置
- [x] 验证：全量 JS `node --check` 与 31 个 JSON 解析 0 错误；Node mock 断言通过（未选省提示、弹层勾选与计数、两城合并 totalCount=24/排序/去重、上拉第 2/3 页只补取新页、单选仍单次请求、起点终点多选 2×2 组合、单侧与全部清除、WXML 事件与标签配对）；本地静态 HTML 无头 Edge 截图核对弹层与卡片文案
- [x] OpenSpec `validate miniprogram-hall-city-multi-select --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志
