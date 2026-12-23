# DB01–DB08 字段恢复与逐列证据核对登记册

> 本文件只登记当前项目资料中能够确认的字段名称、类型/约束线索及缺口。当前包没有包含 DB01–DB08 完整原始字段表，因此不能声称已经恢复出全部字段。没有原始证据的字段不补造；下表的“已恢复”仅表示字段名/部分类型线索在既有记录中明确出现，不代表完整 DDL 已确认。

## 1. 证据等级

| 等级 | 含义 | 允许用途 |
|---|---|---|
| A 已恢复 | 既有字段稿/历史复核记录明确列出字段名及必要定义 | 可进入字段字典候选，仍需逐列核对 |
| B 部分恢复 | 字段名存在，但类型、长度、NULL、默认值或统计数不完整 | 只能作为字段线索 |
| C 约束已知 | 只有关系、唯一键、业务规则，未恢复字段全集 | 记录约束，不推导缺失列 |
| D 缺原稿 | 现有文档无足够证据恢复完整字段 | 需要原始字段文件/用户确认 |

## 2. DB01 用户认证（3 张）

### Users

已恢复字段（后续 13 字段版本）：`Id BIGINT IDENTITY(1,1) NOT NULL`、`UserNo NVARCHAR(32) NOT NULL`、`Nickname NVARCHAR(50) NULL`、`AvatarFileId BIGINT NULL`、`RealName NVARCHAR(50) NULL`、`Gender TINYINT NULL`、`Status TINYINT NOT NULL DEFAULT 1`、`LastLoginAt DATETIME2(3) NULL`、`LastLoginIp VARCHAR(45) NULL`、`CreatedAt DATETIME2(3) NOT NULL DEFAULT SYSUTCDATETIME()`、`UpdatedAt DATETIME2(3) NULL`、`IsDeleted BIT NOT NULL DEFAULT 0`、`RowVersion ROWVERSION NOT NULL`。

索引/关系线索：PK(Id)、UX(UserNo)、候选索引(Status, CreatedAt)、(LastLoginAt)；AvatarFileId → FileRecords.Id。Status 与 IsDeleted 分离。需核对 UserNo 历史稿是否 NVARCHAR(32)；业务编号规范通常为 VARCHAR，但不得在没有原稿时擅改。

证据：A（13 字段后续版本）；旧 11 字段版本不与其混并。

### UserIdentities

已恢复字段名称/类型线索：`Id BIGINT IDENTITY`、`UserId BIGINT`、`ProviderCode VARCHAR(32)`、`ProviderAppId VARCHAR(128) NULL`、`ProviderAppScope VARCHAR(160) NOT NULL`、`IdentityValue NVARCHAR(200)`、`PasswordHash NVARCHAR(500) NULL`、`IsVerified BIT NOT NULL DEFAULT 0`、`VerifiedAt DATETIME2(3) NULL`、`CreatedAt DATETIME2(3)`、`UpdatedAt DATETIME2(3)`。历史统计 12 字段，但仅恢复 11 个字段名称；第 12 字段缺失，禁止臆造。

约束：唯一 `(ProviderCode, ProviderAppScope, IdentityValue)`；ProviderAppScope 必须规范化为非空。早期 IdentityType 版本与后期 ProviderCode/AppId/AppScope 版本不可合并。

证据：B；缺字段 1 个，类型/默认值仍需原稿核对。

### UserSessions

恢复字段名称：`Id`、`UserId`、`RefreshTokenHash`、`DeviceName`、`DeviceType`、`IpAddress`、`UserAgent`、`ExpiresAt`、`RevokedAt`、`CreatedAt`。历史统计 10 字段。RefreshTokenHash 历史类型线索 `NVARCHAR(256)`，但摘要算法、编码方式未确认。

约束：UserId → Users.Id；候选索引 `(UserId, ExpiresAt)`、`ExpiresAt`。只保存 Refresh Token 摘要，不保存原文。

证据：B；需恢复每列 NULL/默认值及会话轮换语义。

## 3. DB02 企业组织（2 张，V1.0 暂缓）

`Organizations`、`OrganizationMembers` 保留历史表目录，不进入当前 V1.0 字段字典和建库范围。本阶段不恢复、不扩展企业字段，不建立当前模块依赖。

## 4. DB03 平台 RBAC（4 张）

表：`Roles`、`Permissions`、`UserRoles`、`RolePermissions`。

已知约束：Roles.RoleCode 唯一；Permissions.PermissionCode 唯一；RolePermissions(RoleId, PermissionId) 唯一；UserRoles 仅表达个人用户与平台角色授权，不能有 OrganizationId/组织作用域。用户禁用/注销后有效会话撤销并阻断角色授权使用；授权撤销保留历史，再次授权新增记录；ExpiresAt 每次鉴权实时校验。

已知字段线索：
- Roles：`RoleCode`；历史字段统计 8/12/13 版本不一致；建议候选 `IsSystemRole` 但未证实原稿。
- Permissions：`PermissionCode`；历史字段统计 9/13/14 版本不一致。
- UserRoles：`UserId`、`RoleId`、`AssignedByUserId`、`AssignedAt`、`ExpiresAt`、`RevokedAt`、`IsEnabled` 为候选线索；历史字段统计 6/11/12 版本不一致。
- RolePermissions：`RoleId`、`PermissionId` 及主键/创建时间线索，完整字段未恢复。

证据：C/B；四表完整字段必须回到原稿恢复。系统角色建议值（PERSONAL_USER、CUSTOMER_SERVICE、FREIGHT_OPERATOR、AUDITOR、PLATFORM_ADMIN、SUPER_ADMIN）属于建议，不作为已确认枚举。

## 5. DB04 司机（4 张）

表：`Drivers`、`DriverCertificates`、`DriverAuditRecords`、`DriverCertificateAuditRecords`。

已知约束：Drivers.UserId 唯一；DriverStatus 与 AuditStatus 分离；身份证密文与 HMAC 摘要分离，展示仅后四位；证件当前版本以 IsCurrent 过滤唯一；两类审核历史只追加。

字段冲突：身份证密文存在 `IdentityNoEncrypted VARBINARY(512)` 与 `IdCardEncrypted NVARCHAR(500)` 两版名称/类型；未确认加密封装前不能选择。HMAC 字段、密钥版本等需与安全设计核对。

证据：C；完整字段、类型、长度、NULL、默认值均待恢复。

## 6. DB05 车辆（4 张）

表：`Vehicles`、`VehicleCertificates`、`VehicleCertificateAuditRecords`、`DriverVehicles`。

V1.0 个人模式覆盖：Vehicles 仅保留 `OwnerUserId` 且 NOT NULL；不保留 `OwnerOrganizationId`，不设置个人/企业所有者二选一 CHECK。

Vehicles 后续稿字段线索（需原稿核对，企业字段剔除后）：`VehicleNo`、`OwnerUserId`、`VehicleType`、`PlateNumber`、`PlateNumberNormalized`、`Brand`、`Model`、`VehicleLength`、`MaxLoadWeight`、`MaxVolume`、`VehicleDescription`、`AuditStatus`、`VehicleStatus`、`AuditRemark`、`AuditedAt`、`CreatedAt`、`UpdatedAt`、`CreatedBy`、`UpdatedBy`、`RowVersion`。历史统计约 21 字段，当前可见线索约 20 个，仍有缺口，禁止补造。

约束：VehicleNo、PlateNumberNormalized 唯一；标准化算法统一；DriverVehicles 授权历史有效期不得重叠，使用事务并发控制。VehicleCertificates 当前版本过滤唯一；CertificateStatus 与 AuditStatus 分离。DriverVehicles 历史统计 16 字段，已恢复 15 个字段名称，缺失 1 个字段不得臆造。

证据：B/C；证件表和授权表字段完整性待恢复。

## 7. DB06 货源（4 张）

表：`Freights`、`FreightTargets`、`FreightAttachments`、`FreightAuditRecords`。

V1.0 范围：货源归属个人货主；FreightTargets 只支持公开或指定司机，不含企业目标/OrganizationId。公开货源不得有目标记录；指定司机货源至少有目标记录。

已知字段/枚举线索：`PriceMode`：1 固定价格、2 自由报价、3 固定价格加议价；`ExpectedFreightAmount DECIMAL(18,2)` 对固定价/议价必填且 >0，自由报价可空；`CurrencyCode CHAR(3)` 当前业务币种 CNY。`FreightStatus`：0 草稿、1 待审核、2 已发布、3 已成交、4 已关闭、5 已过期。`AuditStatus`：0 未提交、1 待审核、2 通过、3 驳回。`OwnerUserId` 为实际操作发布用户。

约束：到期时间由查询/报价接口实时校验；敏感地址/联系人加密，公开接口返回摘要；成交事务锁定货源、处理报价、创建订单/快照/状态历史并写 Outbox。

证据：B/C；四表完整字段、附件字段、审核字段和所有索引待原稿恢复。

## 8. DB07 报价（3 张）

表：`Quotations`、`QuotationRecords`、`QuotationAttachments`。

Quotations 已恢复 18 个字段名称，历史统计 19 个，缺失字段不得臆造：
`Id BIGINT IDENTITY`、`QuotationNo NVARCHAR(32)`、`FreightId BIGINT`、`DriverId BIGINT`、`QuotedAmount DECIMAL(18,2)`、`CurrencyCode CHAR(3) DEFAULT 'CNY'`、`EstimatedLoadingTime DATETIME2(3) NULL`、`EstimatedDeliveryTime DATETIME2(3) NULL`、`TransportPlan NVARCHAR(1000) NULL`、`DriverRemark NVARCHAR(500) NULL`、`ValidUntil DATETIME2(3)`、`QuotationStatus TINYINT DEFAULT 0`、`SubmittedAt DATETIME2(3)`、`LastModifiedAt DATETIME2(3) NULL`、`AcceptedAt DATETIME2(3) NULL`、`CreatedAt DATETIME2(3)`、`UpdatedAt DATETIME2(3)`、`RowVersion ROWVERSION`。

Quotations 唯一 `(FreightId, DriverId)`；撤回后复用主记录，动作写历史。固定价格模式报价金额需匹配货主价格；有效期实时校验。

QuotationRecords 已恢复字段名：`Id`、`QuotationId`、`ActionType`、`PreviousAmount`、`CurrentAmount`、`PreviousStatus`、`CurrentStatus`、`OperatorUserId`、`OperatorType`、`Remark`、`CreatedAt`。历史统计称 10、实际恢复 11；ActionType 1–7、OperatorType 1–3，具体枚举名称待原稿恢复。

QuotationAttachments 已恢复字段名：`Id`、`QuotationId`、`FileId`、`AttachmentType`、`SortOrder`、`CreatedAt`；AttachmentType 1 运输方案、2 车辆资料、3 其他；同报价同文件唯一。

证据：Quotations B（缺 1 字段）；Records/Attachments B（需核对类型、默认值及统计差异）。

## 9. DB08 订单（4 张）

表：`Orders`、`OrderSnapshots`、`OrderStatusRecords`、`OrderCancellationRecords`。

已知约束：Orders.FreightId 唯一；QuotationId 可空，非空时过滤唯一；固定价格直接接单允许无报价。每订单一份 OrderSnapshots，成交时固化必要交易事实。OrderStatusRecords 只追加，主表当前状态与最新历史一致。OrderCancellationRecords 支持多次申请历史，IsActive + `OrderId WHERE IsActive=1` 过滤唯一；已完成订单不得取消，运输开始后取消需双方协商。

订单状态候选：0 待承运确认、1 待运输、2 运输中、3 待签收、4 已完成、5 取消处理中、6 已取消；需与现行撮合流程和 DB09 状态机复核后才能定稿。

缺口：OrderSnapshots 历史统计 36 字段但当前无法恢复完整；OrderCancellationRecords 历史统计 20 字段但仅部分字段可见。不得把 CustomerUserId、DriverId、OrderAmount 等此前讨论的职责候选直接当作原稿已确认字段。

证据：C/D；必须取得完整原始字段稿。

## 10. DB01–DB08 当前恢复结论

| 模块 | 表数（含 DB02 历史表） | 当前证据 | 可否生成字段 DDL |
|---|---:|---|---|
| DB01 | 3 | Users 后续版可恢复；UserIdentities 缺 1 字段；UserSessions 需核类型 | 否 |
| DB02 | 2 | V1.0 暂缓 | 不适用 |
| DB03 | 4 | 仅约束/部分字段线索，版本统计冲突 | 否 |
| DB04 | 4 | 业务约束清楚，字段原稿缺失/密文冲突 | 否 |
| DB05 | 4 | Vehicles 部分字段线索，证件/授权字段不完整 | 否 |
| DB06 | 4 | 枚举和业务约束清楚，完整字段原稿缺失 | 否 |
| DB07 | 3 | 报价主表缺 1 字段，历史表统计冲突 | 否 |
| DB08 | 4 | 快照和取消表字段缺失严重 | 否 |

**结论：** 当前阶段完成了可见证据登记，不等于恢复了 DB01–DB08 完整原始字段字典。要真正完成逐列恢复，需要用户提供或从项目资料库检索到原始字段设计文件；在此之前 DB01–DB08 不进入 DDL。


## 历史资料追溯更新（2026-12-23）

新增追溯记录见 `db01-db08-source-recovery-round1.md`。本次检查了历史 OpenSpec ZIP 与资料库，没有找到独立 DB01–DB08 原始字段文件。历史对话摘要能证明曾生成 DB01/DB06/DB07/DB08 等助手工作稿，但不能恢复完整逐字段原文，也不能证明用户逐字段批准。故原登记中的字段线索全部维持 H/P/R 级，不能升级为 U 级用户确认字段。
