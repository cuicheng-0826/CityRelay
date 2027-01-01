# tasks: miniprogram-role-switch-profile

## 1. 组件与页面开发

- [ ] 1.1 `components/role-switcher/` 身份切换抽屉：身份卡片与状态摘要、目标身份引导、确认切换与横幅反馈
- [ ] 1.2 `pages/driver/apply` 三步聚合引导：步骤条与各步状态、维护页跳转、提交审核入口
- [ ] 1.3 `pages/profile/profile` 双版化：货主版 / 司机版分组、统计头部、切换抽屉入口
- [ ] 1.4 `pages/account/settings` 账户与资质设置：基本资料编辑、资质核验状态、注销与退出、保存资料
- [ ] 1.5 `pages/file/list` 文件列表：筛选、下载、逻辑删除

## 2. 验证

- [ ] 2.1 静态校验：组件与页面文件、JSON、JS 语法、require 引用、WXML 绑定
- [ ] 2.2 场景走查：货主 ⇄ 司机切换全链路（导航/标题/横幅）、未建档引导流、三步状态展示、注销与退出
- [ ] 2.3 `openspec validate --all --strict` 通过

## 3. 文档

- [ ] 3.1 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
