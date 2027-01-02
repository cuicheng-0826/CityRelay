# Tasks

- [x] `assets/icons/sprite.png`：扩展为 8 列 × 7 行（768×672），第 7 行新增 8 个 96×96 线框 / 蓝色信息图标，前 576 行像素逐像素比对无差异
- [x] `utils/icons.js`：`ROWS` 改为 7，登记 8 个新图标（第 6 行 5 个空位以占位符对齐坐标），共 51 个有效图标
- [x] `pages/vehicle/detail.json`：注册 `sprite-icon`，显式配置蓝色导航栏
- [x] `pages/vehicle/detail.wxml/.wxss`：按设计图重构两张卡片（蓝色竖条标题 + 头部描边按钮、车牌框与状态胶囊、带图标信息行、审核提示条、证件标题行、虚线框缩略图更新入口、底部更新链接），移除底部固定操作栏
- [x] `pages/vehicle/detail.js`：新增状态胶囊与业务状态色点类名计算，`mapCertificates` 补充 `pillClass`
- [x] 验证：全量 JS `node --check` 与 31 个 JSON 解析 0 错误；WXML 事件处理器、标签配对与图标登记检查通过；Node mock 断言通过（车辆信息映射、「车辆类型」文案、状态胶囊 / 色点、证件映射、弹层与照片鉴权下载）；本地静态 HTML 无头 Edge 截图核对与设计图布局一致
- [x] OpenSpec `validate miniprogram-vehicle-detail-redesign --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志
