# 变更提案：小程序货主工作台修复（上架确认文案与「个人中心」命名）

## 1. 变更背景

2027-01-02 货主工作台走查发现两处问题：

1. `pages/freight/mine` 点击「上架」时确认弹窗误显示「确定要将 xx 下架吗」——`data-target` 取自 WXML dataset 为字符串，JS 使用严格相等（`target === 3`）判断动作，导致所有动作均落入「下架」文案。
2. 货主端与未登录态底部导航末项、共用页标题与个人中心页标题仍使用「我的」，与司机端不一致；按用户要求统一更名为「个人中心」。

另：用户反馈 `GET /api/quotations/mine?pageIndex=1&pageSize=10` 404，经核查为运行中的 `cityrelay-api` 容器镜像早于 `miniprogram-driver-pages` 后端只读扩展构建（源码与测试已包含该端点），重新发布并重建容器后恢复，无源码改动。

## 2. 变更目标

1. `pages/freight/mine` 动作文案按 `data-action` 显式取「上架 / 暂停 / 恢复 / 下架」，并对 `data-target` 做数值化兜底。
2. 小程序货主端、未登录态底部导航「我的」改为「个人中心」；`pages/profile/profile` 页面标题与共用页 `SHARED_TITLES`、登录页提示同步。

## 3. 范围

- 包含：`src/cityrelay-miniprogram/pages/freight/mine.{js,wxml}`、`components/custom-tabbar/index.js`、`pages/profile/profile.json`、`pages/auth/login.wxml`；`miniprogram-client` MODIFIED `REQ-MINI-005`、`REQ-MINI-007`。
- 不包含：后端源码、数据库结构、权限码与 Web 前端。

## 4. 影响

- 仅小程序端文案与交互提示修正，不改变接口契约与权限判定。
