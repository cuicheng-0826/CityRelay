# Tasks

- [x] 核对效果图与 `GET /api/files/{fileId}/content` 鉴权下载能力
- [x] 重构 `pages/driver/certificate-detail.wxml|wxss|json`：蓝色导航栏与渐变头部、通知条、双联照片卡、业务信息行与复制入口、更新按钮、保密提示；更新/新建态照片区采用双联 `+` 号上传卡
- [x] 实现 `pages/driver/certificate-detail.js`：按证件类型设置正反面标题、带 Bearer 头下载照片到临时路径、点击查看大图／未上传转更新态／失败重试、业务编号复制、加载序号防竞态
- [x] 验证：全量 38 JS / 31 JSON / 26 WXML / 23 页 / 组件 / 图标 / 事件绑定静态校验 0 错误；Node mock 五场景通过；端到端鉴权上传与下载 200、未认证 401
- [x] OpenSpec 严格校验并归档（MODIFIED `REQ-MINI-027`），同步 README、交接提示、已知限制与工作日志
