# Tasks: 修复司机档案页 WXML 编译报错

- [x] 全量排查 25 个 WXML 的插值表达式、括号配对与组件注册，定位 `pages/driver/profile.wxml:51` 唯一非法下标表达式
- [x] `pages/driver/profile.js` 增加 `avatarInitial()` 与 `avatarText`，在登录态、未建档、已建档分支同步计算
- [x] `pages/driver/profile.wxml` 改用 `{{avatarText}}` 显示默认头像首字
- [x] 全量静态校验（37 JS / 30 JSON / 25 WXML）0 错误，Node mock 四场景通过
- [x] 按 OpenSpec 严格校验并归档变更，同步计数与文档
