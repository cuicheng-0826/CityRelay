# Proposal: 登录后司机默认进入货源大厅

## Why

当前个人司机完成登录后默认跳转 `/pages/driver/home`（司机工作台），而司机高频使用的「货源大厅」位于 Tab 1。需求要求登录时选择司机身份默认进入的页面为货源大厅，同时保留司机工作台作为个人中心入口与底部导航 Tab 1 入口。

## What Changes

- `pages/auth/login.js`：`afterLogin()` 中司机首屏由 `/pages/driver/home` 改为 `/pages/index/index`；货主仍为 `/pages/shipper/home`；携带来源页 `redirect` 时仍优先返回来源页。
- `pages/splash/splash.js`：已登录司机启动分流改为 `/pages/index/index`，货主仍为 `/pages/shipper/home`，未登录仍为 `/pages/home/home`。
- `pages/home/home.js`：已登录司机回落到 `/pages/index/index`，货主为 `/pages/shipper/home`。
- 更新 OpenSpec 基线：`REQ-MINI-002`、`REQ-MINI-006`。
- 不改后端、数据库与司机工作台 / 底部导航结构。

## Scope

- 包含：登录成功后的默认落地页、闪屏与首页对已登录司机的分流口径；OpenSpec 基线更新。
- 不包含：司机工作台页面删除或改造；`pages/driver/apply.js` 建档成功后的跳转；后端接口与数据库。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-002`、MODIFIED `REQ-MINI-006`）
- Affected code: `pages/auth/login.js`、`pages/splash/splash.js`、`pages/home/home.js`
- 无数据库、后端接口与部署变更。
