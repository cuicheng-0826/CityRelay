# Tasks

- [x] `pages/index/index.wxml`：筛选栏改为起点 / 终点双卡片（色点、标签、下拉箭头、省市并列选择、分隔线、提示行）；已选后展示「清除」与「清除筛选」；匹配车型 chip 未选中加 `chip-vehicle`
- [x] `pages/index/index.wxss`：新增卡片、色点、箭头、分隔线、提示与 chips 实心/浅蓝描边样式，移除旧下拉框样式
- [x] `pages/index/index.js`：新增 `clearAllFilters()`，保持省市级联、chips 叠加与分页口径不变
- [x] 验证：全量 JS `node --check`、31 个 JSON 解析、WXML 事件处理器与标签配对 0 错误；Node mock 24 项断言通过（登录/闪屏/首页司机落地、筛选参数、清除交互、chips 参数与结构/样式类断言）；本地静态 HTML 无头 Edge 截图核对与参考图布局一致
- [x] OpenSpec `validate miniprogram-hall-filter-cards --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志
