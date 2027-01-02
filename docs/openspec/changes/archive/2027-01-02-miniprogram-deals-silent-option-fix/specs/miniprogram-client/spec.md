## ADDED Requirements

### Requirement: REQ-MINI-028 接口请求选项与业务查询参数隔离

小程序 `utils/api.js` 的接口函数 MUST 将 `silent` 等请求选项与业务查询参数隔离，MUST NOT 把选项对象序列化进查询串。`GET /api/deals/mine` 的 `dealStatus` 仅接受合法枚举值或省略，非数字 MUST NOT 发送；`getMyDealsApi` MUST 支持 `(pageIndex, dealStatus, options)` 调用，并兼容第二参数直接传入选项对象的既有调用（视为请求选项、不发送 `dealStatus` 且应用 `silent`）。货源大厅司机视图统计加载 MUST 以 `silent` 选项调用该接口且不传 `dealStatus`，失败静默不弹全局提示；成交列表页按状态筛选语义 MUST 保持不变。

#### Scenario: 货源大厅发送合法的成交列表查询参数

- **GIVEN** 司机身份用户打开货源大厅并触发司机视图统计加载
- **WHEN** 请求 `GET /api/deals/mine`
- **THEN** 查询参数仅为 `pageIndex=1&pageSize=10`，不包含 `dealStatus` 且不出现 `{"silent":true}` 等非法值，接口返回 200

#### Scenario: 静默请求选项不改变成交列表筛选

- **GIVEN** 页面以 `silent` 选项或数字 `dealStatus` 调用 `getMyDealsApi`
- **WHEN** 发起请求且接口返回失败
- **THEN** 选项仅控制失败是否弹全局提示而不进入查询串，静默调用失败时不弹提示；数字 `dealStatus` 按原值作为查询参数发送，成交列表页按状态筛选行为不变
