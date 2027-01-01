# tasks: miniprogram-onboarding-shell

## 1. 壳层与身份态

- [ ] 1.1 `utils/role.js`：`currentRole`（shipper/driver/guest）读写、`wx.storage` 持久化、登录偏好初始化与司机档案可用性回落
- [ ] 1.2 `components/custom-tabbar/` 自绘底部导航：三套 Tab 集合、活跃态与图标样式、`redirectTo` 切换、共用页标题按身份切换
- [ ] 1.3 `app.json` 移除原生 `tabBar`、新增页面注册（splash/home）与首页顺序调整；全工程 `switchTab` 跳转与既有 Tab 页适配改造

## 2. 引导页与登录

- [ ] 2.1 `pages/splash/splash` 启动闪屏：品牌展示、登录态静默校验、按身份跳转
- [ ] 2.2 `pages/home/home` 未登录首页：欢迎区与登录入口、双身份引导卡片（预置偏好）、热门货源脱敏推荐；已登录重定向对应端首页
- [ ] 2.3 `pages/auth/login` 改造：身份偏好选择、协议勾选前置校验、布局对齐设计图（保留微信一键与手机号密码双通道）

## 3. 验证

- [ ] 3.1 静态校验：`app.json` 严格 JSON、页面与组件文件齐全、JS 语法、`require` 引用、WXML 处理器绑定
- [ ] 3.2 场景走查：闪屏跳转矩阵（未登录/货主/司机）、未登录引导流、登录偏好初始化、Tab 切换与二级页返回、共用页标题切换
- [ ] 3.3 `openspec validate --all --strict` 通过

## 4. 文档

- [ ] 4.1 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
