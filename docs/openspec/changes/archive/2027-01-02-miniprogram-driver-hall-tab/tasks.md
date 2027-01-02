# Tasks

## 1. 壳层与页面

- [x] 1.1 `components/custom-tabbar/index.js`：司机端 Tab 1「货源大厅」路径改指 `/pages/index/index`，更新注释。
- [x] 1.2 `pages/index/index.js`：司机身份加载司机头部与统计（`getCurrentDriverApi`、`getDriverQualificationApi`、`getMyVehiclesApi`、`getMyQuotationsApi`、`getMyDealsApi`，全部静默）；新增 chips 状态与 `onChipTap`；`buildQuery` 叠加快捷筛选；列表口径同步「可看货源」。
- [x] 1.3 `pages/index/index.wxml` / `wxss`：司机头部、统计行、区块标题与 chips（仅 `canQuote && driverHeader` 渲染）。
- [x] 1.4 `utils/api.js`：`browseFreightsApi` 透传 `loadingTimeType`、`requiredVehicleType`。
- [x] 1.5 `pages/driver/home`：移除货源大厅推荐区块、快捷入口「货源大厅」项、`goHall`/`goFreightDetail`、底部导航与 `has-tabbar`；JSON 清理组件注册；清理无引用样式与导入。
- [x] 1.6 `pages/profile/profile.js`：司机工作台入口 `tab:/pages/driver/home` → `/pages/driver/home`。

## 2. 后端

- [x] 2.1 `FreightBrowseController.Browse` 增加可选 `[FromQuery] FreightLoadingTimeType? loadingTimeType`、`VehicleType? requiredVehicleType` 并透传服务层；非法枚举绑定 400。
- [x] 2.2 解决方案构建 0 警告 0 错误；`dotnet publish` + `docker-compose` 重建 `cityrelay-api` 容器并 healthy。

## 3. 验证

- [x] 3.1 `node --check` 通过；WXML/JSON 静态校验与残留引用检查（工作台无 `has-tabbar`/`custom-tabbar`/货源大厅区块）。
- [x] 3.2 Node mock 四场景通过：司机身份大厅（头部/统计/chips 互斥切换）、无启用车辆（chip 隐藏且筛选回退全部）、司机工作台精简（无推荐数据与 `goHall`，统计/自检/车辆保留）、WXML/JSON 壳层约束。
- [x] 3.3 定向集成测试 `FreightBrowseServiceTests` 8/8 通过；端到端验证 `loadingTimeType=99`/`requiredVehicleType=0` 返回 400、合法筛选与不传参数返回 200。

## 4. 归档与文档

- [x] 4.1 `openspec validate --all --strict` 通过后归档本变更（MODIFIED `REQ-MINI-005`/`REQ-MINI-010`，ADDED `REQ-MINI-022`）。
- [x] 4.2 同步 README.md、docs/AI_HANDOFF_PROMPT.md、docs/openspec/docs/08-已知限制与待验证事项.md 计数与条目；追加工作日志。
