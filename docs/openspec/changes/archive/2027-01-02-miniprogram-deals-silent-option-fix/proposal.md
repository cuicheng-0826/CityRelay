# Proposal: 修复货源大厅我的成交请求将静默选项写入 dealStatus 查询参数

## Why

司机端点击「货源大厅」时，控制台报错 `GET /api/deals/mine?pageIndex=1&pageSize=10&dealStatus=%7B%22silent%22%3Atrue%7D 400 (Bad Request)`。根因是 `pages/index/index.js` 的 `loadDriverView()` 以 `api.getMyDealsApi(1, { silent: true })` 调用，而 `utils/api.js` 的 `getMyDealsApi(pageIndex, dealStatus)` 第二参数语义为成交状态枚举，把 `{ silent: true }` 当作 `dealStatus` 序列化进查询串，后端枚举校验失败返回 400；同时 `silent` 选项也未生效，失败时弹出全局错误提示。

## What Changes

- `utils/api.js`：`getMyDealsApi(pageIndex, dealStatus, options)` 改为三参数签名，支持 `options.silent` 并按原语义传给 `request`；兼容第二参数直接传入选项对象的旧调用（识别为选项、不写入 `dealStatus`）；`dealStatus` 仅在非空且非对象时作为查询参数发送。
- `pages/index/index.js`：司机视图统计加载改为 `api.getMyDealsApi(1, null, { silent: true })`，查询参数保持 `pageIndex=1&pageSize=10`，失败静默。
- 更新 OpenSpec 基线 `miniprogram-client`：新增 `REQ-MINI-028` 约束接口请求选项与业务查询参数隔离。
- 不改后端接口、数据库结构与其他页面筛选逻辑。

## Scope

- 包含：「货源大厅」成交统计请求参数修复与静默选项生效；`getMyDealsApi` 调用兼容；OpenSpec 基线新增需求。
- 不包含：后端 `GET /api/deals/mine` 契约调整；其他接口选项机制重构；真机/微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（ADDED `REQ-MINI-028`）
- Affected code: `utils/api.js`、`pages/index/index.js`
- 无数据库、后端接口与部署变更。
