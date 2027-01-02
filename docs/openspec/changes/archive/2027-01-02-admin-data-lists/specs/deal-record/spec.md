## ADDED Requirements

### Requirement: REQ-DEAL-113 后台订单（成交记录）列表查询

系统 MUST 提供 `GET /api/admin/deals` 后台订单列表接口，仅允许账户状态正常且持有 `DEAL_MANAGE` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = DEAL`、`ActionCode = ACCESS_DENIED`、`ResourceType = FREIGHT_DEAL`、`ActionResult = Failure`）。接口 MUST 支持分页、关键字搜索、成交状态筛选与白名单排序，非法参数 MUST 返回 400。一期「订单」即撮合成交记录（`FreightDeals`），仅表示撮合达成，不代表运输订单或运输履约。

#### Scenario: 管理员或审核员查询订单列表

- **GIVEN** 平台存在已创建的成交记录，调用者持有 `DEAL_MANAGE`
- **WHEN** 调用 `GET /api/admin/deals?pageNumber=1&pageSize=20`
- **THEN** 返回 200 与分页结果
- **AND** 列表项包含成交 ID、成交编号、货源 ID/编号/标题快照、货物名称快照、货主用户 ID 与昵称、司机档案 ID、司机用户 ID 与司机姓名、车辆 ID 与车牌/车型快照、成交金额与币种、成交状态、成交时间、关闭时间、创建时间与更新时间
- **AND** 未指定排序时默认按 `id desc` 排列

#### Scenario: 按关键字与成交状态筛选

- **GIVEN** 平台存在多条不同状态与金额的成交记录
- **WHEN** 以成交编号、货源编号、货源标题快照、货物名称快照、车牌号快照、货主昵称或司机姓名作为 `keyword` 查询
- **THEN** 仅返回匹配的成交记录
- **WHEN** 以 `dealStatus=3` 筛选
- **THEN** 仅返回已取消的成交记录

#### Scenario: 按金额排序与分页

- **GIVEN** 平台存在金额不同的成交记录
- **WHEN** 调用 `GET /api/admin/deals?sortBy=dealAmount&sortOrder=asc&pageNumber=2&pageSize=1`
- **THEN** 返回 200，`totalCount` 为全部成交数
- **AND** 结果按成交金额升序排列且仅返回第 2 页 1 条记录

#### Scenario: 无权限或非法参数

- **GIVEN** 调用者为普通用户（无 `DEAL_MANAGE`）
- **WHEN** 调用 `GET /api/admin/deals`
- **THEN** 返回 403「无权查询后台订单列表。」
- **AND** 写入一条失败审计记录
- **WHEN** 管理员传入不在白名单的 `sortBy`（白名单：`id`、`dealNo`、`dealAmount`、`dealStatus`、`acceptedAt`、`createdAt`、`updatedAt`）或非法 `dealStatus`
- **THEN** 返回 400 与明确错误信息
