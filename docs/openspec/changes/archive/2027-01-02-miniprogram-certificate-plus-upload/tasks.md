# Tasks: 证件正面与反面照片改用 + 号上传占位

- [x] 在 `app.wxss` 新增 `.upload-plus-box` / `.upload-plus-sign` / `.upload-plus-text` / `.upload-plus-done` / `.upload-plus-busy`
- [x] 替换 `pages/driver/certificates`、`pages/vehicle/certificates`、`pages/vehicle/detail` 三处正反面照片上传控件为 + 号占位卡片
- [x] 三个页面 JS 的 `chooseFront` / `chooseBack` 增加 `if (this.data.uploading) return` 防重复点击
- [x] 移除三份页面 wxss 中废弃的 `.upload-btn` 样式
- [x] 全量静态校验（37 JS / 30 JSON / 25 WXML）0 错误；Node mock 新建、上传防抖、更新保留三场景通过
- [x] OpenSpec 严格校验并归档，同步计数与文档
