# 变更：货主工作台「我的货源」按状态展示卡片头文案

## 1. 背景

归档变更 `2027-01-02-miniprogram-recruit-card` 后，货主工作台「我的货源」页签仅展示招募中（`freightStatus=3`）的货源，且卡片头文案「当前招募中货源（自行上架）」为固定文本。用户反馈：「我的货源」应包含未上架的货源（草稿、待审核等），卡片头括号内的内容不应是固定状态，而应随货源实际状态变化；已上架的展示「自行上架」。

## 2. 变更内容

1. `pages/shipper/home.js`：去掉「仅招募中」过滤，「我的货源」页签展示本人全部状态货源并按状态排序（招募中 → 待审核 → 草稿 → 已暂停 → 已下架 → 已过期 → 已成交）；新增 `FREIGHT_HEAD_TEXTS` 状态文案映射，卡片头随 `freightStatus` 动态生成（招募中为「当前招募中货源（自行上架）」）；「收到的报价」聚合仍仅针对活跃货源（招募中与已暂停）。
2. `pages/shipper/home.wxml`：卡片头改为 `{{item.headText}}`；空态文案改为「暂无我的货源」。
3. OpenSpec：MODIFIED `REQ-MINI-016`，卡片从「招募中货源」扩展为「全部状态货源」，头部标题随状态动态展示并新增场景。

## 3. 范围

- 包含：`src/cityrelay-miniprogram/pages/shipper/home.{js,wxml}`；`miniprogram-client` MODIFIED `REQ-MINI-016`。
- 不包含：`pages/freight/mine`（已展示全部状态）、后端接口、`utils/freight-card.js` 公共格式化逻辑（不变）。
