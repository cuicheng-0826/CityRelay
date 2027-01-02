# 实施任务：个人中心视觉美化与全项目小图标精灵图

- [x] 生成 `assets/icons/sprite.png`（8×4 格、32 图标：原 16 tabbar 图标 + 微信图标 + 15 彩色小图标），登记 `utils/icons.js` 坐标映射
- [x] 新增 `components/sprite-icon` 裁剪显示组件，迁移 `components/custom-tabbar`、`pages/auth/login`、`pages/profile` 图标引用
- [x] 删除已合并的 `assets/tabbar/` 16 个文件与 `assets/icons/wechat.png`
- [x] 修复司机端 Tab 集合遗漏「工作台」项，增加当前页标识不在集合内时回落集合首项的防御
- [x] 按效果图美化 `pages/profile`：蓝色渐变头部、头像认证徽章、身份胶囊、编号与资质标识、悬浮统计卡与彩色图标分组菜单
- [x] 全量 JS/JSON 静态校验、图标映射校验、Node mock 四场景验证
- [x] 归档变更并同步 README / AI_HANDOFF / 08 已知限制文档
