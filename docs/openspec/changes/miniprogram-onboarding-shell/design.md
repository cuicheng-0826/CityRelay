# 设计：小程序登录引导与双端壳层

## 1. 决策记录

### D1 自绘底部导航组件（用户确认，2027-01-02）

- 原生 `tabBar.list` 上限 5 个且静态注册；双端 Tab 页集合不同（货主：发货/我的货源/撮合成交/我的；司机：货源大厅/我的报价/成交记录/个人中心；未登录：首页/货源大厅/登录/我的），合计 8 个页面超限。
- 官方 `custom-tab-bar` 仅能自定义样式，`wx.switchTab` 目标仍受静态 list 限制，同样不可行。
- 结论：移除 `app.json` 的 `tabBar`，全部页面为普通页面；新增 `components/custom-tabbar/`，每页引入，Tab 切换使用 `wx.redirectTo`（保持 Tab 层级、避免页面栈膨胀），二级页保持 `wx.navigateTo`。

### D2 身份态模型

- `currentRole`（`shipper` / `driver`）为**纯前端展示态**：仅决定导航集合、首页形态与页面标题，不产生任何后端角色或权限含义（货主与司机是业务身份，可并存）。
- 存储于 `wx.storage`（`cityrelay_current_role`）+ `app.globalData.currentRole`；登录时按登录页身份偏好初始化；已登录启动时取上次身份，司机身份可用性以「存在未注销司机档案」为准——档案不存在时强制回落货主端。
- 未登录态 `currentRole = guest`，导航显示未登录集合。

### D3 Tab 集合与共用页面

| 端 | Tab 1 | Tab 2 | Tab 3 | Tab 4 |
|---|---|---|---|---|
| 货主 `shipper` | 发货（`pages/shipper/home`，变更 2 前临时指向我的货源） | 我的货源（`pages/freight/mine`） | 撮合成交（`pages/deal/mine`） | 我的（`pages/profile/profile`） |
| 司机 `driver` | 货源大厅（`pages/index/index`） | 我的报价（`pages/quote/mine`，变更 3 前临时指向货源大厅） | 成交记录（`pages/deal/mine`） | 个人中心（`pages/profile/profile`） |
| 未登录 `guest` | 首页（`pages/home/home`） | 货源大厅（`pages/index/index`，只读浏览） | 登录（`pages/auth/login`） | 我的（`pages/profile/profile`，引导登录） |

- `pages/deal/mine` 与 `pages/profile/profile` 为共用页：按 `currentRole` 切换标题（撮合成交↔成交记录、我的↔个人中心）与内容分组；变更 4 落地双版内容前维持现状内容。
- 货主 Tab 1（`pages/shipper/home`）与司机 Tab 2（`pages/quote/mine`）分属变更 2/3；本变更先按上表「临时指向」接通导航，避免壳层先行时出现死 Tab。

### D4 闪屏生命周期

- `pages/splash/splash` 为 `app.json` 首页：静态品牌展示 + 本地初始化（读令牌、身份、静默校验登录态）；约 2 秒后跳转——已登录按 `currentRole` 进对应端首页（货主→我的货源临时承载 / 变更 2 后→`pages/shipper/home`；司机→货源大厅），未登录→`pages/home/home`。闪屏不发起业务请求，仅做登录态校验（`/api/users/me` 或令牌存在性 + 过期静默刷新）。

### D5 未登录首页

- `pages/home/home`：欢迎区 + 「点击登录/注册」入口；双身份引导卡片（我是个体货主：发布选车、自行上架、摘要报价明细 → 跳登录并预置偏好 shipper；我是个体司机：浏览货源、摘要报价、撮合成交 → 跳登录并预置偏好 driver）；热门货源推荐 2 条（调用既有公开浏览接口，脱敏展示，点击货源详情未登录跳登录）。

### D6 登录页身份偏好与协议勾选

- 身份偏好 chips（个人货主 / 个人司机）写入登录偏好，登录成功后初始化 `currentRole`；文案对齐设计图「登录后可自由切换」。
- 协议勾选（用户协议、隐私政策、撮合信息服务条款）：未勾选时登录/注册按钮禁用或点击提示；协议正文一期仅静态文案页（不新增法律文档）。
- 微信一键登录（`POST /api/auth/wechat/login`）与手机号密码登录（`/api/auth/login`、`/api/auth/register`，`ProviderAppScope=CITYRELAY_MINI`）通道与既有语义不变；不提供短信验证码登录（见 `REQ-MINI-008`）。

### D7 设计图元素降级映射（详见 REQ-MINI-008）

| 设计图元素 | 处理 |
|---|---|
| 司机评分 4.9★ | 不展示（后端无评分数据源） |
| 手机验证码/密码登录 | 仅保留手机号+密码登录 |
| 司机「接单状态」自助开关 | 只读展示司机档案状态（正常=可接单，禁用=平台已暂停），自助开关不提供（与既有规则一致：禁用/恢复属平台侧动作） |
| 解除成交凭证上传 | 仅原因 + 备注（原因多选映射为文本合并） |

## 2. 兼容性

- 既有 3 个 Tab 页业务逻辑不变，仅导航方式由 `switchTab` 改为 `redirectTo`；`app.js` 全局数据新增 `currentRole`，既有 `currentDriver` 等保留。
- 变更 2/3/4 落地前，壳层按 D3 临时指向保证全流程可用。
