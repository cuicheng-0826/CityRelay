# 司机工作台移入个人中心与货源大厅司机视图

## 1. Why

用户要求两件事：

1. 「司机工作台放入个人中心，并且把工作台上的货源大厅移除。」当前司机端 Tab 1（货源大厅）实际指向司机工作台页（`/pages/driver/home`），工作台内嵌「货源大厅 · 有权查看货源」推荐区块；司机核心的看货源、报价动线与资质维护动线混在一个页面，定位不清。
2. 「司机端的资源大厅页面参考 docs/design-img/03_CityRelay_司机端单图/01_个人司机端_工作台.png。」设计图中的司机端首屏为独立货源大厅页：司机头部（姓名、司机编号、车辆摘要、核验标识、接单状态）+ 统计（可看货源 / 已报报价 / 今日撮合成交）+ 货源大厅列表与快捷筛选 chips。

对应调整：司机端 Tab 1 改指货源大厅独立页并按设计图增强；司机工作台由个人中心「司机接单管理」进入并移除货源大厅区块。

## 2. What Changes

1. `components/custom-tabbar/index.js`：司机端 Tab 1「货源大厅」路径改指 `/pages/index/index`（货源大厅独立页）。
2. `pages/index/index.js` / `wxml` / `wxss`：司机身份下顶部渲染司机头部（姓名、编号、车辆摘要、资质核验标识、接单状态只读标签）与统计行（可看货源 / 已报报价 / 今日撮合成交），新增「货源大厅 · 有权查看货源」区块标题与快捷筛选 chips（全部 / 匹配车型 / 尽快装货）；货主与未登录身份不渲染司机视图，原省市级联筛选与内联报价不变。
3. `utils/api.js`：`browseFreightsApi` 透传 `loadingTimeType`、`requiredVehicleType` 快捷筛选参数。
4. 后端 `FreightBrowseController.Browse` 增加可选 `[FromQuery] loadingTimeType`、`requiredVehicleType`（枚举绑定，非法值 400，不传语义不变）；服务层 `BrowseAsync` 既有筛选能力不变。
5. `pages/driver/home`：移除「货源大厅 · 有权查看货源」推荐区块、快捷入口「货源大厅」项与底部 `custom-tabbar`（含 JSON 组件注册与 `has-tabbar` 类）；统计区（可看货源）保留。
6. `pages/profile/profile.js`：司机版「司机接单管理」菜单的「司机工作台」入口从 `tab:` 重定向改为普通 `navigateTo`。
7. OpenSpec：MODIFIED `REQ-MINI-005`（司机接单管理入口补「司机工作台」）、MODIFIED `REQ-MINI-010`（工作台由个人中心进入、不承载底部导航、不含货源大厅区块）、ADDED `REQ-MINI-022`（货源大厅司机视图与浏览筛选扩展）。

## 3. 范围

- 包含：小程序 `components/custom-tabbar`、`pages/index`、`pages/driver/home`、`pages/profile`、`utils/api.js`；后端 `FreightBrowseController`；`miniprogram-client` 三个需求 delta。
- 排除：`FreightBrowseService.BrowseAsync` 筛选语义不变（服务层早已支持三类筛选）；报价/议价接口；Web 端；原生 `tabBar`（继续禁用）。
