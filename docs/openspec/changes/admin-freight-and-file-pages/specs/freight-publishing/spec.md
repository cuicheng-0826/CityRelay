## ADDED Requirements

### Requirement: REQ-FREIGHT-037 后台货源列表查询

系统 MUST 提供只读后台货源列表接口 `GET /api/admin/freights`，仅账户正常且持有 `FREIGHT_AUDIT` 权限（沿用既有货源权限码）的操作人可访问。接口 MUST 支持分页、关键字、货源状态与审核状态筛选及白名单排序，非法参数 MUST 返回 400；列表项 MUST 仅返回非敏感货源字段与货主昵称，MUST NOT 返回地址、装卸货联系人及联系电话；列表为只读，不提供任何写操作；无权限 MUST 返回 403 并写失败审计。

#### Scenario: 管理员或审核员分页查询全部货源

- **GIVEN** 操作人账户正常且持有 `FREIGHT_AUDIT` 权限
- **WHEN** 请求 `GET /api/admin/freights` 且未指定排序
- **THEN** 返回全部货源的分页结果，默认按 ID 倒序
- **AND** 每项包含货源编号、货主用户 ID 与昵称、标题、货物名称与类型、重量/体积/数量及单位、起终点省市区编码、装货时间类型与起止时间、计价方式/期望价/币种、可见范围、货源状态、审核状态、版本、最近审核意见与审核时间、发布时间、过期时间、创建时间与更新时间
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
