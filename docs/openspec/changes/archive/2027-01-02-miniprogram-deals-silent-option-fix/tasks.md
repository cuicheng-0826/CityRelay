# Tasks

- [x] `utils/api.js`：`getMyDealsApi(pageIndex, dealStatus, options)` 支持 `options.silent` 并透传给 `request`；兼容第二参数为选项对象的旧调用；`dealStatus` 仅在非空且非对象时写入查询参数
- [x] `pages/index/index.js`：司机视图统计加载改为 `api.getMyDealsApi(1, null, { silent: true })`
- [x] 验证：全量 JS `node --check`、31 个 JSON 解析 0 错误；Node mock 9 项断言通过（三参数/旧选项对象/数字筛选/静默选项不进入查询串、失败不弹 toast、货源大厅 onShow 实际请求 `GET /api/deals/mine` 参数仅为 `pageIndex=1&pageSize=10`）
- [x] OpenSpec `validate miniprogram-deals-silent-option-fix --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志
