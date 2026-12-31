# 货源发布、审核与管理设计

## 1. 技术约束

- C# / .NET 10 / ASP.NET Core Web API
- EF Core 10 + SQL Server
- MSTest（单元测试 + 集成测试）
- Clean Architecture 分层：Domain / Application / Infrastructure / WebApi
- 单一主 DbContext：`CityRelayDbContext`
- 时间统一 UTC，数据库列使用 `DATETIME2(3)`
- 外键一律 `NO ACTION`
- 敏感数据：详细地址与联系电话使用 AES-256-GCM 加密保存

## 2. 分层职责

### Domain 层

枚举统一为 `: byte` 底层强类型枚举：

| 枚举 | 取值 | 底层 |
| --- | --- | --- |
| `FreightStatus` | 1 草稿、2 待审核、3 招募中、4 暂停、5 下架、6 过期、7 成交 | byte |
| `FreightAuditStatus` | 1 未提交、2 待审核、3 通过、4 拒绝 | byte |
| `FreightLoadingTimeType` | 1 指定时间段、2 可协商、3 尽快 | byte |
| `FreightPricingType` | 1 固定价格、2 自由报价、3 固定价格可议价 | byte |
| `FreightVisibilityType` | 1 公开、2 指定司机、3 公开并指定司机优先 | byte |
| `FreightAttachmentType`（新增） | 1 货物图片、2 其他资料 | byte |

实体属性同步改为强类型枚举：

- `Freight.LoadingTimeType`、`Freight.PricingType`、`Freight.VisibilityType`、
  `Freight.FreightStatus`、`Freight.AuditStatus`
- `FreightAuditRecord.PreviousAuditStatus`（可空）、`CurrentAuditStatus`
- `FreightAttachment.AttachmentType`

新增纯规则集合 `FreightValidationRules`：

- `ValidateQuantityPair`：数值与单位必须同空同非空，非空数值必须大于零。
- `ValidateLoadingTimeRange`：指定时间段要求开始与结束均非空且结束不早于开始；
  可协商与尽快要求两者均为空。
- `ValidatePricing`：固定价格与固定价格可议价要求预期价格大于零；自由报价要求为空。
- `ValidateRegion`：省、市编码必填且非空，区县允许为空。
- `RequiresVersionIncrement`：判定被修改字段是否影响报价条件。

### Application 层

新增 `CityRelay.Application/Freights` 命名空间，定义五个业务契约与对应 DTO：

| 契约 | 职责 |
| --- | --- |
| `IFreightManagementService` | 发布货源、查询本人货源、修改货源、变更货源状态、本人货源分页 |
| `IFreightAuditService` | 本人货源上架与审核历史查询（取消管理员审核后不再提供提交与审核处理） |
| `IFreightTargetService` | 添加指定司机、移除指定司机、查询指定司机名单 |
| `IFreightAttachmentService` | 添加附件、移除附件、查询附件列表 |
| `IFreightBrowseService` | 司机侧货源分页浏览、货源详情与可见性判定 |

DTO 遵循既有约定：请求使用 `init` 只读属性，不直接暴露 EF 实体；
敏感字段不通过 DTO 的密文字段外泄，只返回按权限解密后的明文或 `null`。

### Infrastructure 层

新增 `CityRelay.Infrastructure/Services/Freights` 命名空间，实现上述五个契约。
服务实现模式与司机侧、车辆侧保持一致：

- 归属校验在服务层强制执行，控制器只传递令牌中的当前用户主键。
- 审核状态更新与审核历史新增在同一事务内提交。
- 版本递增与旧报价失效在同一事务内提交。
- 并发敏感写操作使用 `RowVersion` 乐观并发令牌。

### WebApi 层

新增五个控制器，继承 `CityRelayControllerBase`：

| 控制器 | 路由 | 职责 |
| --- | --- | --- |
| `FreightController` | `api/freights` | 发布、修改、详情、状态变更、本人货源分页 |
| `FreightAuditController` | `api/freight-audits` | 本人货架上架与审核历史查询 |
| `FreightTargetController` | `api/freight-targets` | 指定司机添加与移除 |
| `FreightAttachmentController` | `api/freight-attachments` | 附件添加与移除 |
| `FreightBrowseController` | `api/freight-browse` | 司机侧货源浏览与详情 |

## 3. 枚举化改造与模型快照

改造前货源枚举为 `int` 底层，映射通过 `.HasConversion<byte>()` 完成；
`FreightAuditRecords.PreviousAuditStatus`/`CurrentAuditStatus`、
`FreightAttachments.AttachmentType` 为实体层裸 `byte`。

改造后：

- 枚举底层类型统一为 `byte`，EF Core 默认将 `byte` 枚举映射为 `TINYINT`，
  与改造前的列类型完全一致。
- 移除 `.HasConversion<byte>()` 与 `.HasConversion<byte?>()`，
  改为由枚举底层类型直接决定列类型。
- 默认值由 `.HasDefaultValue(FreightVisibilityType.Public)` 等保持不变，
  取值同为 1，数据库默认值语义不变。
- `FreightAttachments.AttachmentType` 原本就是 `byte` 属性，
  改为 `: byte` 底层枚举后列类型仍为 `TINYINT`。

因此改造后 EF 模型快照与数据库结构均不发生变化，
`dotnet ef migrations has-pending-model-changes` 应报告无待变更。

## 4. 货源档案管理

### 4.1 发布货源

- `PublisherUserId` 取自当前登录用户，货主不能为他人发布。
- 发布人账户必须为正常状态。
- `FreightNo` 唯一，采用 `F` 前缀 + 时间戳 + 随机后缀，长度不超过 32 字符上限。
- 新建货源 `FreightStatus = 草稿`，`AuditStatus = 未提交`，`FreightVersion = 1`。
- `PublishedAt` 在货源首次进入招募中时写入。
- 敏感字段（起点详细地址、终点详细地址、装货联系电话、卸货联系电话）
  使用 AES-256-GCM 加密后写入对应密文字段；明文不落库。
- 联系电话为空时不写入密文。

### 4.2 数值与单位

三组数值（重量、体积、数量）分别遵循：

- 数值与单位同时为空，或同时非空。
- 非空数值必须大于零。
- 只填写数值不填写单位，或只填写单位不填写数值，都必须拒绝。

### 4.3 地区信息

- 起点与终点的省份编码、城市编码必填且非空。
- 区县编码允许为空。
- 详细地址属于敏感信息，加密保存；列表接口不返回，详情接口按权限解密返回。

### 4.4 装货时间类型

| 类型 | 规则 |
| --- | --- |
| 指定时间段 | 开始与结束时间均必填，结束时间不得早于开始时间 |
| 可协商 | 开始与结束时间必须为空 |
| 尽快 | 开始与结束时间必须为空 |

### 4.5 定价模式

| 模式 | 规则 |
| --- | --- |
| 固定价格 | 预期价格必填且大于零 |
| 自由报价 | 预期价格必须为空 |
| 固定价格可议价 | 预期价格必填且大于零 |

币种默认为 `CNY`，只接受长度为 3 的字母数字组合，统一大写保存。

### 4.6 修改货源

- 仅发布人本人可修改。
- 已成交货源不允许修改影响成交条件的字段。
- 修改影响报价条件的字段时递增 `FreightVersion`，
  并在同一事务内失效旧版本未完成报价（见 4.8）。
- 修改不触发版本递增的字段时，`FreightVersion` 保持不变。
- 修改后不重置 `AuditStatus`（2027-01-01 取消管理员审核后调整），已上架货源保持招募中与审核通过。
- 使用 `RowVersion` 做并发检查。
- 采用全量替换语义：请求中携带的非敏感字段整体覆盖原值，
  未携带的可空字段按清空处理，并计为字段变化。
  客户端应先读取货源详情再整体提交，避免误清空未修改的字段。
- 例外：起点地址、终点地址、装货联系电话、卸货联系电话为密文存储，
  请求未携带时保留原值，不计为字段变化。
- `LoadingTimeType`、`PricingType`、`VisibilityType` 为必填枚举，
  请求未携带时取值为 `0`，落在基线 `CHECK` 约束之外，
  服务层 MUST 在写库前拒绝该取值。

### 4.7 货源状态变更

| 动作 | 允许的当前状态 | 目标状态 |
| --- | --- | --- |
| 暂停 | 招募中 | 暂停 |
| 恢复 | 暂停 | 招募中 |
| 下架 | 草稿、待审核、招募中、暂停 | 下架 |
| 置过期 | 招募中、暂停 | 过期 |

- 待审核与招募中由审核流程驱动，货主不能直接设置。
- 已下架、已过期、已成交的货源不允许再变更状态。
- 置过期同时要求 `ExpiresAt` 已到期。
- 使用 `RowVersion` 做并发检查。

### 4.8 版本递增与旧报价失效

影响报价条件的字段集合（见 proposal 5.1）发生变化时，在同一事务内：

1. 递增 `Freights.FreightVersion`。
2. 查询该货源旧版本下 `IsActive = 1` 且状态属于未完成集合
   （待货主确认、议价中）的报价。
3. 将这些报价的 `QuotationStatus` 置为已失效、
   `InvalidatedAt` 置为当前时间、`IsActive` 置为 `false`。
4. 为每条被失效的报价新增一条 `QuotationRecords`：
   `ActionType` 为系统使报价失效，`OperatorType` 为系统，
   `FreightVersion` 记为旧版本，`SequenceNumber` 为该报价历史序号加一。

`QuotationRecords.SequenceNumber` 的并发安全性依赖
`Quotations` 上的事务隔离，本期采用 `Serializable` 隔离级别。

`RowVersion` 只用于乐观并发控制，不替代 `FreightVersion`。

## 5. 货源自行上架与上架历史

> 2027-01-01 调整：取消管理员审核，由发布人自行上架，见 `changes/freight-publishing-adjust/`。

### 5.1 状态流转

```
草稿 ──自行上架──> 招募中 ──暂停──> 暂停 ──恢复──> 招募中
  │                  │  │
  │                  │  ├──下架──> 下架 ──重新上架──> 招募中
  │                  │  └──过期──> 过期（仅到期后）
  └──下架──> 下架
```

- 仅货源发布人本人可变更状态；非发布人（含平台后台账号）上架他人货源返回 404。
- 上架允许的当前状态为草稿、待审核、下架；暂停状态的目标状态招募中表示恢复。
- 上架时审核状态置为通过（3），首次上架写入 `PublishedAt`，重新上架保持 `PublishedAt` 不变。
- 上架校验有效期未过（已过期拒绝）；可见性为指定司机时必须至少存在一条指定司机记录。
- 已过期、已成交的货源不再允许变更状态；目标状态与当前状态一致时幂等返回。

### 5.2 事务与并发

- `Freights` 主表状态更新与 `FreightAuditRecords` 新增必须在同一事务内提交。
- 状态变更使用 `RowVersion` 乐观并发，不一致时抛出
  `DbUpdateConcurrencyException`，由控制器基类映射为 HTTP 409。

### 5.3 上架留痕

每次自行上架新增一条 `FreightAuditRecords`：

- `AuditRecordNo` 唯一，采用 `FAR` 前缀 + 时间戳 + 随机后缀。
- `FreightVersion` 记录上架时的货源版本。
- `AuditAction` 固定为 `Approved`（通过）。
- `PreviousAuditStatus` 为上架前审核状态，`CurrentAuditStatus` 为通过。
- `OperatorUserId` 为发布人，`OperatorType` 为普通用户（`NormalUser`）。
- `AuditRemark` 为「发布人自行上架。」。

暂停、恢复、下架、置过期与修改资料不新增记录；
系统已不再写入提交、拒绝与重新提交动作。

### 5.4 上架历史查询

`GET /api/freight-audits/{freightId}/history` 仅返回当前用户本人货源的记录，
按记录时间升序；非本人货源返回空列表。原提交审核、审核通过、审核拒绝、
待审核分页端点已移除。

## 6. 指定司机名单

- 只有发布人本人可维护名单。
- 可见性为公开时不允许维护名单，添加与移除都被拒绝。
- 添加的司机必须存在，且不是已注销档案。
- 同一货源同一司机只能存在一条指定关系，
  由 `UQ_FreightTargets_Freight_Driver` 兜底，服务层在添加前显式检查。
- 可见性为指定司机时，名单为空不允许上架。
- `CreatedByUserId` 取当前操作者。

## 7. 货源附件

- 只有发布人本人可维护附件。
- 附件类型取 1 货物图片、2 其他资料。
- 同一货源不得重复关联同一个文件，由 `UQ_FreightAttachments_Freight_File` 兜底。
- 文件本体由 `FileRecords` 管理，添加附件时校验：
  文件存在、分类为货源图片或货源其他资料、状态有效未删除、归属于当前操作者。
- `SortOrder` 必须大于等于零。
- 移除附件只解除关联，不删除文件记录。

## 8. 货源浏览与可见性

### 8.1 浏览条件

司机侧浏览只返回：

- `FreightStatus = 招募中`（3）。
- `AuditStatus = 通过`（3）。
- 未过期货源（`ExpiresAt` 为空或不早于当前时间）。

### 8.2 可见性判定

| 可见性 | 判定 |
| --- | --- |
| 公开 | 所有符合条件的司机可见 |
| 指定司机 | 只有名单内司机可见 |
| 公开并指定司机优先 | 所有符合条件的司机可见，名单内司机优先展示 |

优先展示实现为：排序时名单内司机对应的货源排在前面，
使用 `FreightTargets` 关联查询实现，不修改货源主表。

### 8.3 敏感字段展示

| 字段 | 发布人 | 可见的司机 |
| --- | --- | --- |
| 起点详细地址 | 可见 | 可见 |
| 终点详细地址 | 可见 | 不可见 |
| 装货联系电话 | 可见 | 可见 |
| 卸货联系电话 | 可见 | 不可见 |

不可见时 DTO 返回 `null`，不返回密文。

### 8.4 报价资格

浏览接口不替代报价资格校验。司机是否可报价由报价模块在提交报价时
独立校验司机档案、审核状态、证件有效性、车辆与授权等条件。

## 9. 时间与并发约定

- 应用层一律使用 `DateTime.UtcNow`。
- 装货时间段比较使用完整时间戳。
- 货源过期判定使用 `DateTime.UtcNow`。
- 审核、版本递增、状态变更均使用 `RowVersion` 乐观并发。
- 事务隔离级别：审核类操作使用 `ReadCommitted`，
  版本递增与报价失效使用 `Serializable`。

## 10. 测试架构

### 单元测试

- `FreightValidationRules`：数值与单位配对、零值拒绝、装货时间联动、
  定价联动、地区编码必填、影响报价条件字段判定。

### 集成测试

使用独立 SQL Server 测试库，验证：

- 发布货源生成唯一 `FreightNo`，初始版本为 1，状态为草稿。
- 敏感字段密文入库，明文不落库。
- 数值缺单位、零值被拒绝。
- 装货时间类型联动、定价模式联动。
- 修改本人货源成功、修改他人货源被拒绝。
- 修改影响报价条件字段后版本递增，旧版本报价被失效且写入报价历史。
- 修改不影响报价条件字段后版本不变。
- 发布人自行上架新增上架历史（动作通过、操作人为发布人、包含版本）；重新上架追加记录；非本人查询返回空。
- 可见性为公开时不允许维护指定名单；指定司机模式名单为空时拒绝上架。
- 指定司机重复添加被唯一约束拦截。
- 附件添加时文件归属校验失败被拒绝。
- 浏览只返回招募中且审核通过的货源，可见性判定正确。
- 司机不可见时敏感地址与电话返回 `null`。
