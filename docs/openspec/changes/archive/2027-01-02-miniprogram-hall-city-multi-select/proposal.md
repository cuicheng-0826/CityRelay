# Proposal: 货源大厅城市筛选改为多选

## Why

「货源大厅」路线筛选卡片中的城市选择沿用了原生单选 picker，一次只能选择一个城市；司机常需同时关注省内多个城市的货源，需要支持多选并合并展示结果。后端 `GET /api/freight-browse` 仅接受单一起点 / 终点城市查询参数，一期不调整后端接口，需在小程序端完成多选交互与结果合并。

## What Changes

- `pages/index/index.wxml`：城市选择由原生 picker 改为可点击区域并唤起底部多选弹层（城市行勾选、清空、确定(n)、遮罩点击关闭）；提示行与底部提示改为多选口径文案。
- `pages/index/index.wxss`：新增城市多选弹层（遮罩、面板、选项勾选态、底部按钮）样式。
- `pages/index/index.js`：
  - 数据由单选索引 `originCityIndex` / `destCityIndex` 改为多选编码数组 `originCityCodes` / `destCityCodes` 及展示文案 `*CityLabel`、`*CityHint`；
  - 新增 `openOriginCityModal` / `openDestCityModal` / `openCityModal`、`toggleCityOption`、`clearModalSelection`、`closeCityModal`、`confirmCityModal`；
  - 列表加载改为按已选城市（起点与终点同时多选时为城市组合）拆分请求，单城市仍单次请求；多组合时按每组合第 1..pageIndex 页合并、按 id 去重、按后端排序口径重排后截取当前页，并按组合缓存分页结果，`totalCount` 取各组合之和；
  - 省份变更、单侧清除与全部清除同步清理城市多选。
- 更新 OpenSpec 基线 `REQ-MINI-022`。
- 不改后端接口、数据库与其他页面。

## Scope

- 包含：货源大厅起点 / 终点城市多选弹层交互、展示文案与列表合并筛选；OpenSpec 基线更新。
- 不包含：后端 `GET /api/freight-browse` 多城市参数扩展；其他筛选器与页面；真机 / 微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-022`）
- Affected code: `pages/index/index.wxml`、`pages/index/index.wxss`、`pages/index/index.js`
- 无数据库、后端接口与部署变更。
