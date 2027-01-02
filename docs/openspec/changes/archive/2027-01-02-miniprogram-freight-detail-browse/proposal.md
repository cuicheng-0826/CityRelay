# 货源详情页按查看者身份加载

## 1. Why

用户在小程序端点击货源详情时出现 `GET http://localhost:5237/api/freights/2 404`。排查发现两层原因：

1. 数据层：本地测试库 `Freights` 表当前为空（历史测试数据已清空），货源 2 确实不存在，404 是数据缺失下的正确响应；页面已有「货源不存在或不可见」错误态兜底。
2. 实现缺陷：`pages/freight/detail.js` 被货主与司机双端复用（货源大厅、司机工作台、我的报价、成交详情、货主工作台等入口），但统一调用了**本人货源**接口 `GET /api/freights/{id}`（`GetOwnFreightAsync`，仅发布人可访问）。司机查看他人货源必然 404，无法进入详情页报价与议价，违背基线 `REQ-MINI-004` 对司机「货源详情报价与议价入口」的要求。

后端既有浏览详情接口 `GET /api/freight-browse/{id}` 已满足双场景：发布人本人任意状态可见完整敏感信息；非发布人仅可见招募中且审核通过且未过期的货源并脱敏返回（仅起点地址与装货联系电话）。

## 2. What Changes

1. `utils/api.js` 新增 `getFreightBrowseDetailApi`（`GET /api/freight-browse/{freightId}`，支持 `silent`）。
2. `pages/freight/detail.js` 的 `loadDetail` 改用浏览详情接口；货主工作台、我的货源、发布页等**发布人自身场景**仍调用本人详情接口（列表静默补全与状态操作不变）。
3. ADDED `REQ-MINI-021`：货源详情页按查看者身份加载与不可见错误态。
4. 无后端改动，无需重建 API 容器。

## 3. 范围

- 包含：`src/cityrelay-miniprogram/utils/api.js`、`src/cityrelay-miniprogram/pages/freight/detail.js`；`miniprogram-client` ADDED `REQ-MINI-021`。
- 排除：后端 `FreightBrowseService.GetDetailAsync` 语义不变；「我的货源」静默详情补全（本人接口）不变。
