# Proposal: 货源大厅路线筛选按设计图重构为起点 / 终点卡片

## Why

「货源大厅」当前路线筛选为并排两列的四个灰底下拉框（起点省份、起点城市、终点省份、终点城市），与参考设计图不一致。设计图中快捷筛选 chips 下方为左右并排的两张白色描边卡片：卡片头部为色点、标签与下拉箭头，中部为「选择省份 - 选择城市」并列选项，底部提示「先选省份再选城市」，卡片下方提示「选择省份后匹配城市」；同时选中 chip 为品牌蓝实心胶囊，未选中的「匹配车型」为浅蓝描边。

## What Changes

- `pages/index/index.wxml`：筛选栏重构为起点 / 终点两张卡片；卡片头部（起点绿色圆点、终点橙色圆点 + 标签 + 下拉箭头）与省份选择项共用省份 picker，城市选择项为独立 picker 且未选省份时禁用；已选省份后卡片显示「清除」，下方提示行显示「清除筛选」；「匹配车型」chip 未选中时增加 `chip-vehicle` 样式。
- `pages/index/index.wxss`：重写筛选栏卡片、色点、下拉箭头、分隔线、提示行及 chips 选中态样式，移除旧 `.filter-cell`/`.picker-value`/`.picker-placeholder` 样式。
- `pages/index/index.js`：新增 `clearAllFilters()` 同时清空起点与终点筛选并刷新列表；其余筛选与分页口径不变。
- 更新 OpenSpec 基线 `REQ-MINI-022`。
- 不改后端接口、数据库与其他页面。

## Scope

- 包含：货源大厅路线筛选 UI 与清除交互、chips 选中态视觉；OpenSpec 基线更新。
- 不包含：后端 `GET /api/freight-browse` 契约变更；货源卡片、内联报价、其他页面；真机/微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-022`）
- Affected code: `pages/index/index.wxml`、`pages/index/index.wxss`、`pages/index/index.js`
- 无数据库、后端接口与部署变更。
