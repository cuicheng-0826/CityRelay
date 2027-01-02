# 司机工作台恢复承载底部导航并新增工作台 Tab

## Why

用户要求司机工作台页面底部增加自定义 tabbar。此前 `miniprogram-driver-hall-tab` 将工作台改为个人中心普通导航页且不承载底部导航；现在司机端需要以 Tab 形式直达工作台（资质自检、接单状态与当前接单车辆），工作台恢复为司机端首个 Tab 并挂载自绘底部导航。

## What Changes

- 司机端 Tab 集合由 4 个扩展为 5 个：工作台（`/pages/driver/home`，home 图标）/ 货源大厅 / 我的报价 / 成交记录 / 个人中心；货主端与未登录态集合不变。
- 司机工作台页恢复挂载自绘底部导航（`active="workbench"` 高亮定位），恢复 `has-tabbar` 底部留白与组件注册；个人中心「司机接单管理」入口保留，两种进入路径并存。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-007`、`REQ-MINI-010`）
- Affected code: `src/cityrelay-miniprogram`（`components/custom-tabbar`、`pages/driver/home`）
