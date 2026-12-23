# DB01–DB08 历史资料追溯与字段恢复第一轮

> 追溯日期：2026-12-23。本文是资料溯源与证据分级记录，不是字段定稿。历史助手输出、字段工作稿和用户明确确认必须分开。用户曾要求恢复原始字段并明确不得把摘要或助手建议当成用户确认字段；本报告遵循该约束。

## 1. 本轮检索范围与结果

已检查当前可访问的项目资料库及历史 OpenSpec ZIP：

- `城际物流平台_V1.0_OpenSpec_标准OpenSpec文档包.zip`
- `城际物流平台_V1.0_OpenSpec_字段字典工作稿.zip`
- `城际物流平台_V1.0_OpenSpec_全库审查更新版.zip`
- `城际物流平台_V1.0_OpenSpec_DB09-DB13完成版.zip`
- `城际物流平台_V1.0_OpenSpec_全库字段审查第一轮.zip`
- `城际物流平台_V1.0_OpenSpec_全库第二轮统一复核更新版.zip`
- 当前撮合平台范围复核版及 1–4 任务阶段成果版。

检索结论：
1. 较早的 `database-field-dictionary.md` 对 DB01–DB08 主要是表清单、关系和业务约束级说明，没有逐表完整字段行。
2. 较早 `database-review.md` 明确写明 DB01–DB08 完整逐字段原始字典并未全部纳入 OpenSpec 包。
3. `field-audit-round1.md` 明确 DB01–DB03 缺完整逐字段原始字典，DB04–DB08 仅有部分字段概要；只有 DB09–DB13 在该版本中附有较详细字段表。
4. 本轮可访问资料库中没有找到独立的 DB01–DB08 原始 Excel/Word/Markdown/SQL 字段表文件。
5. 历史对话检索可确认曾经生成过 DB01、DB06、DB07、DB08 的较完整助手工作稿，但当前可检索到的历史摘要没有包含全部逐字段原文。不能把“曾生成过工作稿”当成“已经找回原始字段资料”。

## 2. 证据分级

| 级别 | 说明 | 能否作为用户确认字段 |
|---|---|---|
| U 用户明确确认 | 用户明确选择/批准字段或规则 | 是，限明确确认范围 |
| H 历史助手工作稿 | 历史助手曾生成的字段设计稿；用户仅说“继续”不等于逐字段批准 | 否，需逐项复核 |
| P 部分字段线索 | 摘要或复核记录中出现字段名/类型，但不完整 | 否 |
| R 关系/规则 | 只恢复表关系、唯一键、状态或业务规则 | 否 |
| M 缺失原稿 | 当前可访问资料无法恢复 | 否 |

本轮没有找到可证明 DB01–DB08 全字段逐项获得用户确认的证据。除明确的业务范围决策外，历史助手工作稿一律标记 H/P，不升级为 U。

## 3. 按模块恢复结果

### DB01 用户认证（3 表）

**Users — P/H，可恢复后续 13 字段版本的字段线索：**
`Id BIGINT IDENTITY(1,1) NOT NULL`、`UserNo NVARCHAR(32) NOT NULL`、`Nickname NVARCHAR(50) NULL`、`AvatarFileId BIGINT NULL`、`RealName NVARCHAR(50) NULL`、`Gender TINYINT NULL`、`Status TINYINT NOT NULL DEFAULT 1`、`LastLoginAt DATETIME2(3) NULL`、`LastLoginIp VARCHAR(45) NULL`、`CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()`、`UpdatedAt DATETIME2(3) NULL`、`IsDeleted BIT NOT NULL DEFAULT 0`、`RowVersion ROWVERSION NOT NULL`。

注意：历史存在 11 字段早期版本；当前记录对应后续 13 字段版本。字段行是历史助手输出线索，不代表用户逐字段确认。需恢复原始表稿核实 UserNo 的 NVARCHAR/VARCHAR 选择、全部索引和 FK。

**UserIdentities — P：**已恢复 11 个字段名称/类型线索：`Id BIGINT IDENTITY`、`UserId BIGINT`、`ProviderCode VARCHAR(32)`、`ProviderAppId VARCHAR(128) NULL`、`ProviderAppScope VARCHAR(160) NOT NULL`、`IdentityValue NVARCHAR(200)`、`PasswordHash NVARCHAR(500) NULL`、`IsVerified BIT NOT NULL DEFAULT 0`、`VerifiedAt DATETIME2(3) NULL`、`CreatedAt DATETIME2(3)`、`UpdatedAt DATETIME2(3)`。历史统计 12 字段，缺少第 12 字段名称；不得猜测。唯一键线索 `(ProviderCode, ProviderAppScope, IdentityValue)`。

**UserSessions — P：**已恢复字段名称：`Id`、`UserId`、`RefreshTokenHash`、`DeviceName`、`DeviceType`、`IpAddress`、`UserAgent`、`ExpiresAt`、`RevokedAt`、`CreatedAt`。RefreshTokenHash 曾有 `NVARCHAR(256)` 类型线索；完整 NULL/默认值和轮换规则缺失。只存 Refresh Token 摘要，不存原文；摘要算法/编码未确认。

### DB02 企业组织（2 表）

`Organizations`、`OrganizationMembers` 暂缓，不属于 V1.0 当前实施范围。本轮不恢复企业字段，也不把历史企业字段纳入当前数据库字段字典。

### DB03 平台 RBAC（4 表）

表名已知：`Roles`、`Permissions`、`UserRoles`、`RolePermissions`。

已恢复规则（R）：`Roles.RoleCode` 唯一；`Permissions.PermissionCode` 唯一；`RolePermissions(RoleId, PermissionId)` 唯一；当前 V1.0 `UserRoles` 只表达个人用户的平台角色，不包含 OrganizationId/企业作用域。

历史字段统计互相冲突：Roles 曾出现 8/12/13 字段版本；Permissions 9/13/14；UserRoles 6/11/12。UserRoles 曾出现 `UserId`、`RoleId`、`AssignedByUserId`、`AssignedAt`、`ExpiresAt`、`RevokedAt`、`IsEnabled` 等候选字段，但无法证明它们属于同一最终版本。RolePermissions 完整字段也未恢复。

结论：仅有部分字段/约束线索（P/R），四表均缺完整原稿（M）。

### DB04 司机（4 表）

表名：`Drivers`、`DriverCertificates`、`DriverAuditRecords`、`DriverCertificateAuditRecords`。

规则线索（R）：`Drivers.UserId` 唯一；司机业务状态与审核状态分离；证件当前版本按证件类型建立 `IsCurrent` 过滤唯一；审核历史只追加。

冲突（P）：身份证密文列曾出现 `VARBINARY(512)` 与 `NVARCHAR(500)` 两种不同类型/命名方案。未找回加密封装原文，不能自行选择其中一个。四表完整字段、NULL、默认值、索引列和外键仍缺（M）。

### DB05 车辆（4 表）

表名：`Vehicles`、`VehicleCertificates`、`VehicleCertificateAuditRecords`、`DriverVehicles`。

历史字段线索（P）：Vehicles 去除企业所有者字段后，曾出现 `VehicleNo`、`OwnerUserId`、`VehicleType`、`PlateNumber`、`PlateNumberNormalized`、`Brand`、`Model`、`VehicleLength`、`MaxLoadWeight`、`MaxVolume`、`VehicleDescription`、`AuditStatus`、`VehicleStatus`、`AuditRemark`、`AuditedAt`、`CreatedAt`、`UpdatedAt`、`CreatedBy`、`UpdatedBy`、`RowVersion` 等字段名。历史统计约 21 个字段，当前可恢复名称约 20 个，不能补猜缺失列。

规则线索（R）：VehicleNo、标准化车牌唯一；证件当前版本过滤唯一；司机车辆授权保留历史、有效期不得重叠。DriverVehicles 历史统计 16 字段，当前恢复 15 个字段名，缺 1 个字段。证件表/审核表完整字段缺失（M）。

当前范围约束（U）：V1.0 只保留个人所有者 `OwnerUserId`，不设置 `OwnerOrganizationId`。这项是当前范围裁剪，不等于旧字段稿曾如此定义。

### DB06 货源（4 表）

表名：`Freights`、`FreightTargets`、`FreightAttachments`、`FreightAuditRecords`。

历史对话摘要显示 2026-12-23 05:02 左右曾生成四表完整助手工作稿（H），包含字段类型/NULL/默认值/索引/FK/CHECK；但当前可访问文件包并未包含该四表逐字段原文，历史检索摘要也未返回逐列内容。因此本轮不能声称逐字段恢复成功。

可恢复业务规则（R）：PriceMode 1 固定价格、2 自由报价、3 固定价格加议价；固定价/议价需 ExpectedFreightAmount > 0，自由报价可空；FreightStatus 0草稿、1待审核、2已发布、3已成交、4已关闭、5已过期；AuditStatus 0未提交、1待审核、2通过、3驳回。V1.0 FreightTargets 仅公开或指定司机，不含企业目标。完整字段表仍缺（M）。

### DB07 报价（3 表）

表名：`Quotations`、`QuotationRecords`、`QuotationAttachments`。

**Quotations — P：**已恢复 18 个字段名称，历史统计 19 个：`Id`、`QuotationNo`、`FreightId`、`DriverId`、`QuotedAmount`、`CurrencyCode`、`EstimatedLoadingTime`、`EstimatedDeliveryTime`、`TransportPlan`、`DriverRemark`、`ValidUntil`、`QuotationStatus`、`SubmittedAt`、`LastModifiedAt`、`AcceptedAt`、`CreatedAt`、`UpdatedAt`、`RowVersion`。部分类型线索：QuotedAmount DECIMAL(18,2)、CurrencyCode CHAR(3) 默认 CNY、TransportPlan NVARCHAR(1000)、DriverRemark NVARCHAR(500)、状态 TINYINT。第 19 字段缺失，不得猜测。

**QuotationRecords — P：**已恢复 11 个字段名称：`Id`、`QuotationId`、`ActionType`、`PreviousAmount`、`CurrentAmount`、`PreviousStatus`、`CurrentStatus`、`OperatorUserId`、`OperatorType`、`Remark`、`CreatedAt`。历史统计曾称 10 字段，存在版本/统计冲突。

**QuotationAttachments — P：**已恢复 6 个字段名称：`Id`、`QuotationId`、`FileId`、`AttachmentType`、`SortOrder`、`CreatedAt`；附件类型候选 1运输方案、2车辆资料、3其他。

规则线索（R）：`(FreightId, DriverId)` 唯一；报价状态 0待确认、1已接受、2已拒绝、3已撤回、4已失效；撤回后再次报价复用主记录、历史写入 QuotationRecords。历史助手工作稿完整逐字段原文尚未从文件库恢复（H/M）。

### DB08 订单（4 表）

表名：`Orders`、`OrderSnapshots`、`OrderStatusRecords`、`OrderCancellationRecords`。

历史对话摘要显示 2026-12-23 05:35 左右曾生成四表完整助手工作稿（H），但当前可访问文件包没有 DB08 逐字段原文。后续历史记录明确：OrderSnapshots 历史统计 36 字段、OrderCancellationRecords 历史统计 20 字段，但当前可恢复字段不完整。

规则线索（R）：Orders.FreightId 唯一；QuotationId 可空且非空过滤唯一；OrderSnapshots 每订单一份；OrderStatusRecords 只追加；OrderCancellationRecords 多次申请历史并通过 IsActive + OrderId 过滤唯一限制活动申请。订单状态候选 0待承运确认、1待运输、2运输中、3待签收、4已完成、5取消处理中、6已取消，需与当前撮合业务流程状态机再次核对。

特别标记：历史助手工作稿中曾建议 `OrderSnapshots` 增加 `QuotedAmount`、`TransportPlan`、`DriverRemark`，以及 `Orders` 增加 `StatusBeforeCancellation`；这些是助手建议，不是已确认字段。`QuotationId` 是否 NOT NULL 仍缺少明确原稿证据。不得据此补齐字段。

## 4. 本轮可确定的交付结论

| 模块 | 历史资料恢复结果 | 用户逐字段确认状态 | 下一步处理 |
|---|---|---|---|
| DB01 | 部分字段名/类型线索 | 未证明完整确认 | 找回原始 3 表字段稿；先核 UserIdentities 缺失列 |
| DB02 | 暂缓 | 当前范围已明确暂缓 | 不恢复企业设计 |
| DB03 | 关系/约束和少量候选字段 | 未证明完整确认 | 找回 4 表原稿，解决字段统计多版本冲突 |
| DB04 | 规则/密文冲突 | 未证明完整确认 | 找回 4 表原稿，核实加密列类型 |
| DB05 | Vehicles 部分字段名；DriverVehicles 缺 1 字段 | 未证明完整确认 | 找回 4 表原稿并核证件字段 |
| DB06 | 业务规则/状态可恢复；字段表原文缺失 | 未证明逐字段确认 | 需要原始四表字段稿或历史输出原文 |
| DB07 | 主表 18/19、历史表 11、附件 6 字段名线索 | 未证明逐字段确认 | 找回原始三表字段稿，查缺失字段和统计差异 |
| DB08 | 业务约束/状态候选可恢复；快照/取消表缺失 | 未证明逐字段确认 | 找回原始四表字段稿，尤其 36/20 字段表 |

## 5. 明确不能做的推断

- 不将“用户说继续/可以继续”解释为对助手生成字段、类型和索引的逐项批准。
- 不把助手工作稿升级为用户确认的正式字段。
- 不从字段数量差额推断缺失字段名称。
- 不把 DB02 企业字段移入 V1.0 当前模型。
- 不因为 DB06/DB08 曾生成过“完整工作稿”的摘要，就声称当前已经找回原始逐字段内容。
- 不生成正式 DDL 或 EF Core Migration。

## 6. 完成 DB01–DB08 字段确认所需的最小资料

要完成真正的“原始字段资料补齐与最终字段确认”，需要至少一种可核验材料：

1. 原始数据库设计 Word/Excel/PDF/Markdown/SQL 文件；或
2. 历史对话中 DB01–DB08 完整字段表的导出/复制文本；或
3. 用户逐模块明确确认的字段表版本。

收到资料后按字段逐行核对：字段名、类型、长度/精度、NULL、默认值、主外键、唯一/普通/过滤索引、CHECK、字段用途、证据来源和确认状态。无法恢复的字段继续标记待确认，不猜测。

## 7. 本轮状态

- 已完成：历史 OpenSpec ZIP 检查、文件库检索、历史对话摘要追溯、证据等级建立、DB01–DB08 恢复结果登记。
- 未完成：找回 DB01–DB08 全部原始逐字段正文；用户逐字段最终确认；正式字段字典定稿。
- DDL 门槛：**不通过**。
