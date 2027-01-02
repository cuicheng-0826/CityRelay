# Tasks

- [x] 定位根因：`utils/upload.js` 未透传选图本地路径，司机证件详情页与车辆证件两处弹层上传后仅切换文案、不渲染图片
- [x] `utils/upload.js`：`chooseAndUpload` 在返回的文件元数据上附加 `localPath`（本地临时路径，向后兼容）
- [x] `pages/driver/certificate-detail.js` / `.wxml` / `.wxss`：新增 `formFrontPath`/`formBackPath` 与 `loadFormPhoto`，上传后立即回显、更新态与草稿恢复时经鉴权下载回显，渲染缩略图与「点击替换」角标
- [x] `pages/vehicle/detail.js` / `.wxml`：新增 `formFrontPath`/`formBackPath` 与 `loadFormPhoto`，新建弹层清空回显、更新弹层回显既有照片、上传后立即回显，渲染缩略图与「点击替换」角标
- [x] `pages/vehicle/certificates.js` / `.wxml`：同上统一车辆证件页弹层照片回显
- [x] `app.wxss`：上传框 `position: relative; overflow: hidden` 与共用缩略图/角标样式 `.upload-plus-img`、`.upload-plus-badge`
- [x] 验证：全量 JS（`node --check`）/ 31 个 JSON 解析 / 23 个 WXML 事件处理器与 `<view>` 标签配对 0 错误；Node mock 14 项断言全通过（车辆详情与车辆证件页的列表加载、更新弹层经鉴权下载回显既有照片、下载携带 Bearer 头与 `/api/files/{id}/content`、上传后本地路径立即回显并复位 `uploading`、新建弹层清空回显、更新提交沿用原 `frontFileId`/`backFileId`）；司机证件详情页回显此前已以同法验证（上传回显、更新态复用缓存路径、鉴权下载回显）
- [x] OpenSpec `validate miniprogram-cert-photo-preview --strict` 通过（`REQ-MINI-023` 正文 490 字符、`REQ-MINI-026` 正文 332 字符，均在 500 字符内）；归档并同步 README、交接提示、已知限制与工作日志
