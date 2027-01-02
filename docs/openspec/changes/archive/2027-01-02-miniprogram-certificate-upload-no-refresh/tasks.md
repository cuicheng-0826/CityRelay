# Tasks

- [x] 定位上传后「整页刷新」根因：`onShow` 重入时整页切回加载态并复位编辑态与表单字段
- [x] `utils/upload.js` 取消选图时 reject，复位上传中状态（解决后续点击无响应）
- [x] `pages/driver/certificate-detail.js` 区分首次加载与重入，保留编辑态与已填写/已上传内容，并新增本地草稿恢复机制
- [x] `pages/vehicle/certificates.js`、`pages/vehicle/detail.js` 同步避免选图后弹层被整页加载态覆盖
- [x] 验证：全量 38 JS / 31 JSON / 26 WXML / 23 页静态校验 0 错误；上传后重入、取消选图、页面重载草稿恢复等五场景 Node mock 通过
- [x] OpenSpec 严格校验并归档（MODIFIED `REQ-MINI-026`、`REQ-MINI-027`），同步 README、交接提示、已知限制与工作日志
