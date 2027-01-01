## ADDED Requirements

### Requirement: REQ-FREIGHT-037 后台货源列表查询

系统 MUST 提供后台货源列表接口 `GET /api/admin/freights`，仅账户正常且持有 `FREIGHT_AUDIT` 权限（沿用既有货源权限码）的操作人可访问。接口 MUST 支持分页、关键字、货源状态与审核状态筛选及白名单排序，非法参数 MUST 返回 400；列表项 MUST 仅返回非敏感货源字段、货主昵称与并发令牌 `rowVersion`，MUST NOT 返回地址、装卸货联系人及联系电话；无权限 MUST 返回 403 并写失败审计。

#### Scenario: 管理员或审核员分页查询全部货源

- **GIVEN** 操作人账户正常且持有 `FREIGHT_AUDIT` 权限
- **WHEN** 请求 `GET /api/admin/freights` 且未指定排序
- **THEN** 返回全部货源的分页结果，默认按 ID 倒序
- **AND** 每项包含货源编号、货主用户 ID 与昵称、标题、货物名称与类型、重量/体积/数量及单位、起终点省市区编码、装货时间类型与起止时间、计价方式/期望价/币种、可见范围、货源状态、审核状态、版本、最近审核意见与审核时间、发布时间、过期时间、创建时间、更新时间与 `rowVersion`
- **AND** 不返回地址（明文或密文）、装卸货联系人、联系电话等敏感信息

#### Scenario: 按关键字与状态筛选

- **GIVEN** 存在多个不同标题、货物、货主与状态的货源
- **WHEN** 以货源编号、标题、货物名称或货主昵称作为 `keyword` 查询（去首尾空白，超过 100 字符截断）
- **THEN** 仅返回包含该关键字的匹配货源
- **WHEN** 指定 `freightStatus`（1–7）与 `auditStatus`（1–4）或二者组合
- **THEN** 仅返回同时满足状态条件的货源

#### Scenario: 排序与分页

- **GIVEN** 列表排序字段限于 `id`、`freightNo`、`freightStatus`、`auditStatus`、`freightVersion`、`publishedAt`、`createdAt`、`updatedAt`，默认 `id` 倒序
- **WHEN** 指定白名单排序字段与 `asc` 或 `desc`，以及 `pageNumber`（默认 1，≥1）与 `pageSize`（默认 20，1–100）
- **THEN** 按对应字段排序并返回指定页数据与总数

#### Scenario: 无权限拒绝并写失败审计

- **GIVEN** 操作人不具备 `FREIGHT_AUDIT` 权限
- **WHEN** 请求 `GET /api/admin/freights`
- **THEN** 系统返回 403「无权查询后台货源列表。」
- **AND** 写入 `ModuleCode=FREIGHT`、`ActionCode=ACCESS_DENIED`、`ResourceType=FREIGHT`、`ActionResult=Failure`、摘要含「无权查询后台货源列表」的审计日志

#### Scenario: 非法查询参数返回 400

- **WHEN** `pageNumber < 1`、`pageSize` 超出 1–100、`freightStatus` 或 `auditStatus` 为未定义枚举值、`sortBy` 不在白名单或 `sortOrder` 非 `asc`/`desc`
- **THEN** 系统返回 400

### Requirement: REQ-FREIGHT-038 后台货源上下架

系统 MUST 提供后台货源状态变更接口 `PUT /api/admin/freights/{freightId}/status`，仅账户正常且同时具备 `PLATFORM_ADMIN` 角色与 `FREIGHT_AUDIT` 权限的操作人可调用，仅支持上架（含从暂停恢复，`targetStatus=3`）与下架（`targetStatus=5`），请求 MUST 携带并发令牌 `rowVersion`。成功 MUST 同事务写入成功审计并更新货源；上架（非恢复）MUST 同步写入上架历史。发布人自行上下架接口 `PUT /api/freights/{freightId}/status` 归属规则不变，后台账号调用仍返回 404。

#### Scenario: 平台管理员上架货源

- **GIVEN** 操作人持有启用的 `PLATFORM_ADMIN` 角色与 `FREIGHT_AUDIT` 权限，货源为草稿、待审核或已下架且未过期
- **WHEN** 请求 `PUT /api/admin/freights/{freightId}/status?targetStatus=3&rowVersion=...`
- **THEN** 返回 204，货源状态变为招募中，审核状态置为通过，首次上架写入 `PublishedAt`（重新上架保留原值）
- **AND** 新增一条 `FreightAuditRecords`：备注「后台管理员上架。」、操作人为当前操作人、`OperatorType` 为平台后台管理员、版本为当前货源版本
- **AND** 写入 `ModuleCode=FREIGHT`、`ActionCode=FREIGHT_STATUS_CHANGE`、`ResourceType=FREIGHT`、`ActionResult=Success`、摘要含「后台管理员上架货源」的审计日志

#### Scenario: 恢复上架与下架

- **GIVEN** 货源为暂停状态，操作人已授权
- **WHEN** 请求 `targetStatus=3`
- **THEN** 货源恢复为招募中，审核状态与发布时间不变，不新增上架历史，审计摘要含「恢复上架货源」
- **GIVEN** 货源为草稿、待审核、招募中或暂停状态
- **WHEN** 请求 `targetStatus=5`
- **THEN** 货源状态变为已下架，不新增上架历史，审计摘要含「后台管理员下架货源」
- **WHEN** 目标状态与当前状态一致
- **THEN** 幂等返回 204，不刷新更新时间、不新增审计与上架历史

#### Scenario: 权限不足或账户不可用被拒绝

- **GIVEN** 操作人仅持有 `FREIGHT_AUDIT`（平台审核员）或不具备任何权限
- **WHEN** 调用后台货源状态变更接口
- **THEN** 返回 403「无权变更货源状态。」
- **AND** 写入 `FREIGHT`/`ACCESS_DENIED`/`FREIGHT` 失败审计（摘要含「无权变更货源状态」），货源状态不变
- **GIVEN** 操作人账户被禁用或不存在
- **WHEN** 调用该接口
- **THEN** 返回 400 且不写失败审计

#### Scenario: 状态与业务校验

- **WHEN** 货源为已过期或已成交时尝试上架或下架
- **THEN** 返回 400「当前货源状态不允许上架或恢复。」或「当前货源状态不允许下架。」
- **WHEN** 货源已超过有效期仍尝试上架，或指定司机可见的货源未指定任何司机
- **THEN** 分别返回 400「货源已过期，不能上架。」与「指定司机可见的货源必须至少指定一位司机。」
- **WHEN** `targetStatus` 为暂停、置过期等其他值或未定义枚举、`rowVersion` 为空、货源不存在
- **THEN** 分别返回 400、404「货源不存在。」

#### Scenario: 并发冲突

- **GIVEN** 货源状态已被其他操作变更且并发令牌已变化
- **WHEN** 使用旧的 `rowVersion` 请求后台状态变更
- **THEN** 返回 409「数据已被其他操作修改，请刷新后重试。」，货源状态保持变更后结果
