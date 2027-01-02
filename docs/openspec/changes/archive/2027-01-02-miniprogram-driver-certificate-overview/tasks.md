# Tasks: 我的证件分类概览与按类型详情及返回刷新

- [x] 重构 `pages/driver/certificates.{js,wxml,wxss,json}`：蓝色渐变头部、提示条、三类证件分组卡、+ 号占位缩略图、拍摄指南与保密提示，注册 `sprite-icon`
- [x] 新增 `pages/driver/certificate-detail.{js,wxml,wxss,json}` 并在 `app.json` 注册，按 `type` 区分标题、提示与当前版本详情/表单
- [x] 详情页复用 `app.wxss` 共用 + 号上传卡片与上传中防抖，提交成功后设置 `certificatesDirty` 并返回
- [x] 列表页 `onShow` 清除刷新标记并重新拉取，按当前版本聚合三类证件状态与字段
- [x] 全量静态校验（38 JS / 31 JSON / 26 WXML、23 页、10 种图标、事件绑定）0 错误；Node mock 五场景通过
- [x] OpenSpec 严格校验并归档，同步计数与文档
