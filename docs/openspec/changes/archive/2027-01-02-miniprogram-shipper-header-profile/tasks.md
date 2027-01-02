# tasks: miniprogram-shipper-header-profile

## 1. 实现

- [x] 1.1 生成默认头像资源 `assets/images/default-avatar.png`（160×160 圆形人物头像）
- [x] 1.2 `pages/shipper/home.wxml` 头部替换为个人信息头部（头像、昵称 + 个人货主、三项内联统计、分隔线、自主发布审核已通过标识）与蓝色渐变「发布新货源」按钮
- [x] 1.3 `pages/shipper/home.wxss` 新增头部与按钮样式（蓝色渐变、装饰圆、白底绿字状态胶囊、居中渐变发布按钮）
- [x] 1.4 `pages/shipper/home.js` 新增 `nickname` 数据，`onShow` 从 `token.getUser()` 读取并缺省回退「货主用户」

## 2. 验证

- [x] 2.1 `node --check pages/shipper/home.js` 通过，WXML 事件处理器与资源存在性校验通过，Edge 预览渲染与参考图核对
- [x] 2.2 `openspec validate --all --strict` 通过

## 3. 文档

- [x] 3.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
