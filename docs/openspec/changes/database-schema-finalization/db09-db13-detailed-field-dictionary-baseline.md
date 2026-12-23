# DB09–DB13 详细字段字典工作稿（历史底稿保全）

> 本文件保留上一轮 OpenSpec 中 DB09–DB13 的详细字段表格，作为字段证据底稿，不是当前权威字段定义。
>
> 当前权威范围和修订以同目录 `database-field-dictionary.md`、`db09-db13-field-audit.md` 为准。尤其注意：
> - 旧稿中的企业组织字段/分支已被 V1.0 个人用户撮合平台范围决策取代；
> - TransportLocationRecords 为可选/暂缓，GPS 不默认启用；
> - DB09–DB11 只提供轻量级过程记录，不代表完整 TMS/平台承运；
> - 旧稿中出现的状态枚举、NULL、默认值、类型和索引均需按复核报告重新确认；
> - 该底稿不能直接用于生成 DDL，不能将候选字段视为已批准字段。
>
> 保留此文件是为了防止覆盖历史字段证据，并便于逐列差异比对。

---

# DB01–DB13 数据库字段字典与统一类型基线（全库工作稿）

> 状态：当前 OpenSpec 保持 54 张逻辑表基线。已完成 DB01–DB13 第二轮跨模块一致性复核，但 DB01–DB08 完整逐字段资料尚不齐全，DB09–DB13 仍有字段类型/约束差异待落实，不能声称 54 张表均已逐字段定稿。差异详见同目录 field-audit-round1.md 与 field-audit-round2.md。本文不代表 SQL Server DDL、EF Core 迁移或数据库集成测试已完成。

## 1. 全局类型与命名规范

| 数据语义 | SQL Server 类型 | 规则 |
|---|---|---|
| 主键/外键 | BIGINT IDENTITY(1,1) / BIGINT | 业务编号与数据库主键分离 |
| 业务编号 | VARCHAR(32) | 编号字符集受控，唯一索引 |
| 中文文本 | NVARCHAR(n) | 明确长度；长正文才用 NVARCHAR(MAX) |
| 金额 | DECIMAL(18,2) + CHAR(3) | 币种默认 CNY；金额不得使用浮点数 |
| 重量/体积 | DECIMAL(18,3) | 单位在字段说明或业务规格中明确 |
| 经纬度 | DECIMAL(10,7) | 纬度 -90..90，经度 -180..180 |
| UTC 时间 | DATETIME2(3) | 全系统 UTC；应用层负责时区转换 |
| 状态/类型 | TINYINT | 枚举需有明确值域和迁移规则 |
| 布尔 | BIT | 显式 NOT NULL 和默认值 |
| 并发令牌 | ROWVERSION | 仅用于可更新主表，不可由应用赋值 |
| IP | VARCHAR(45) | 兼容 IPv4/IPv6 |
| 文件哈希 | VARCHAR(128) | 固定算法和编码，例如 SHA-256 十六进制 |
| 加密字段 | VARBINARY(MAX) | 密文之外保存 KeyVersion；不得明文索引 |

公共字段按表生命周期选用：CreatedAt DATETIME2(3) NOT NULL；CreatedBy BIGINT NULL；UpdatedAt/UpdatedBy 仅可变主表；RowVersion 仅并发更新表。历史流水表只追加，通常不设 UpdatedAt/RowVersion。

## 2. DB01–DB13 表清单

| 模块 | 表 | 数量 |
|---|---|---:|
| DB01–03 用户、组织、权限 | Users, UserIdentities, UserSessions, Organizations, OrganizationMembers, Roles, Permissions, UserRoles, RolePermissions | 9 |
| DB04–05 司机、车辆 | Drivers, DriverCertificates, DriverAuditRecords, DriverCertificateAuditRecords, Vehicles, VehicleCertificates, VehicleCertificateAuditRecords, DriverVehicles | 8 |
| DB06 货源 | Freights, FreightTargets, FreightAttachments, FreightAuditRecords | 4 |
| DB07 报价 | Quotations, QuotationRecords, QuotationAttachments | 3 |
| DB08 订单 | Orders, OrderSnapshots, OrderStatusRecords, OrderCancellationRecords | 4 |
| DB09–10 运输与跟踪 | Transports, TransportDriverRecords, TransportVehicleRecords, TransportNodeRecords, TransportNodeAttachments, TransportLocationRecords | 6 |
| DB11 签收与异常 | ReceiptRecords, ReceiptAttachments, TransportExceptions, TransportExceptionRecords, TransportExceptionAttachments | 5 |
| DB12 消息中心 | Notifications, UserNotifications, NotificationTemplates, NotificationDeliveryRecords, UserNotificationSettings | 5 |
| DB13 系统管理与基础设施 | SystemConfigurations, FileRecords, OperationAuditRecords, LoginAuditRecords, DictionaryTypes, DictionaryItems, AdministrativeRegions, BackgroundJobs, BackgroundJobExecutionRecords, OutboxMessages | 10 |
| **合计** | **54 张逻辑表** | **54** |

### 2.1 第二轮复核：DB13 表清单基线

当前文档仍以本节 54 张表清单为准，DB13 保持 10 张：SystemConfigurations、FileRecords、OperationAuditRecords、LoginAuditRecords、DictionaryTypes、DictionaryItems、AdministrativeRegions、BackgroundJobs、BackgroundJobExecutionRecords、OutboxMessages。近期对话中的 FileReferences/OperationLogs/AuditLogs/Dictionaries 九表方案属于待统一差异，尚未批准替换当前表清单。详细差异见 field-audit-round2.md。未经正式决策不得增删表或改变总数。

## 3. DB01–DB08 既有设计基线

DB01–DB08 的表清单、主要字段、唯一键、业务状态和跨表规则沿用本变更目录既有审查报告及前序字段字典设计。其详细字段长度、NULL、默认值、索引 INCLUDE 列仍标记为待统一逐列复核，不因本次补齐 DB09–DB13 而自动视为 SQL DDL 定稿。

### DB01–DB03 关键约束

- `UserIdentities(ProviderCode, ProviderAppScope, IdentityValue)` 唯一；外部身份按提供方及应用/租户命名空间识别。
- `OrganizationMembers(OrganizationId, UserId)` 唯一。
- `Roles.RoleCode`、`Permissions.PermissionCode` 唯一；`RolePermissions(RoleId, PermissionId)` 唯一。
- `UserRoles` 对平台级与组织级作用域使用分离过滤唯一索引。
- Refresh Token 只保存哈希/摘要，不保存原文。

### DB04–DB05 关键约束

- `Drivers.UserId` 唯一；身份证密文保存，另存 HMAC 摘要用于重复校验，展示只使用后四位。
- `Vehicles.OwnerUserId` 与 `OwnerOrganizationId` 恰好一个非空；VehicleNo、标准化车牌唯一。
- 司机车辆授权保留多段历史；有效期重叠通过事务并发控制阻止。

### DB06–DB08 关键约束

- 货源价格模式：1 固定价格、2 自由报价、3 固定价格加议价；货源状态与审核状态分离。
- `FreightTargets` 司机/企业目标二选一；指定可见范围与目标记录跨表一致性在提交审核事务校验。
- `Quotations(FreightId, DriverId)` 唯一；撤回后重新报价复用主记录，历史写入 `QuotationRecords`。
- `Orders.FreightId` 唯一；`Orders.QuotationId` 非空时过滤唯一；一个订单最多一条运输记录。
- 订单成交、报价接受/失效、订单快照、状态历史和 Outbox 事件必须在同一事务提交。
- `OrderCancellationRecords` 使用 `IsActive` 和 `OrderId WHERE IsActive=1` 过滤唯一索引。

## 4. DB09–DB10 运输与跟踪（6 张）

### 4.1 Transports（运输主表）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| TransportNo | VARCHAR(32) | 否 | UQ | 运输业务编号 |
| OrderId | BIGINT | 否 | UQ/FK Orders | 一个订单最多一条运输记录 |
| TransportStatus | TINYINT | 否 | 0 | 运输状态，见下 |
| ActualDriverId | BIGINT | 否 | FK Drivers | 当前实际承运司机投影 |
| ActualVehicleId | BIGINT | 是 | FK Vehicles | 当前实际承运车辆投影；开始运输前必须确定 |
| PlannedLoadingAt | DATETIME2(3) | 是 | NULL | 计划装货时间 |
| ActualLoadingAt | DATETIME2(3) | 是 | NULL | 实际装货时间 |
| DepartedAt | DATETIME2(3) | 是 | NULL | 实际发车时间 |
| EstimatedArrivalAt | DATETIME2(3) | 是 | NULL | 预计到达时间 |
| ActualArrivalAt | DATETIME2(3) | 是 | NULL | 实际到达时间 |
| StartedAt | DATETIME2(3) | 是 | NULL | 运输开始时间 |
| CompletedAt | DATETIME2(3) | 是 | NULL | 运输完成时间 |
| LastLatitude | DECIMAL(10,7) | 是 | NULL | 最后有效纬度 |
| LastLongitude | DECIMAL(10,7) | 是 | NULL | 最后有效经度 |
| LastLocationAt | DATETIME2(3) | 是 | NULL | 最后有效定位时间 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

状态：0待开始、1待装货、2装货中、3待发车、4运输中、5已到达、6运输完成、7已终止。状态变化必须经应用层状态机验证；异常另由 DB11 管理。运输开始前必须确认审核有效的车辆并校验司机车辆授权。

约束/索引：PK(Id)、UQ(TransportNo)、UQ(OrderId)；索引 `(TransportStatus, PlannedLoadingAt)`、`(ActualDriverId, TransportStatus, CreatedAt)`；FK OrderId/ActualDriverId/ActualVehicleId；CHECK 状态枚举、坐标范围及 CompletedAt 不早于 StartedAt。主表当前司机/车辆是快速读取投影，变更历史为审计依据，二者必须同事务更新。

### 4.2 TransportDriverRecords（运输司机变更历史）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| TransportId | BIGINT | 否 | FK Transports | 运输 ID |
| DriverId | BIGINT | 否 | FK Drivers | 司机 ID |
| ChangeType | TINYINT | 否 | 1 | 1初始指派、2更换、3解除 |
| IsCurrent | BIT | 否 | 1 | 当前司机标记 |
| EffectiveAt | DATETIME2(3) | 否 | — | 生效时间 |
| EndedAt | DATETIME2(3) | 是 | NULL | 结束时间 |
| ChangedByUserId | BIGINT | 是 | FK Users | 操作人；系统操作可空 |
| ChangeReason | NVARCHAR(500) | 是 | NULL | 变更原因 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

唯一过滤索引 `(TransportId) WHERE IsCurrent=1`；普通索引 `(DriverId, EffectiveAt)`；CHECK ChangeType、EndedAt>=EffectiveAt；历史行只追加，不物理删除。更换司机时同事务关闭旧行、插入新行、更新 Transports.ActualDriverId。

### 4.3 TransportVehicleRecords（运输车辆变更历史）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| TransportId | BIGINT | 否 | FK Transports | 运输 ID |
| VehicleId | BIGINT | 否 | FK Vehicles | 车辆 ID |
| ChangeType | TINYINT | 否 | 1 | 1初始指派、2更换、3解除 |
| IsCurrent | BIT | 否 | 1 | 当前车辆标记 |
| EffectiveAt | DATETIME2(3) | 否 | — | 生效时间 |
| EndedAt | DATETIME2(3) | 是 | NULL | 结束时间 |
| ChangedByUserId | BIGINT | 是 | FK Users | 操作人 |
| ChangeReason | NVARCHAR(500) | 是 | NULL | 变更原因 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

唯一过滤索引 `(TransportId) WHERE IsCurrent=1`；普通索引 `(VehicleId, EffectiveAt)`；CHECK 变更类型、时间范围。更换车辆必须校验车辆审核状态、货源车辆要求、实际司机对车辆的授权有效期，并在同一事务更新主表投影。

### 4.4 TransportNodeRecords（运输节点）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| NodeNo | VARCHAR(32) | 否 | UQ | 节点业务编号 |
| TransportId | BIGINT | 否 | FK Transports | 运输 ID |
| NodeType | TINYINT | 否 | — | 节点类型 |
| NodeStatus | TINYINT | 否 | 1 | 1有效、2已更正、3已作废 |
| OccurredAt | DATETIME2(3) | 否 | — | 实际发生时间 |
| ReportedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 平台接收时间 |
| Latitude/Longitude | DECIMAL(10,7) | 是 | NULL | 节点坐标，成对出现 |
| AddressDescription | NVARCHAR(300) | 是 | NULL | 位置描述，避免不必要的完整敏感地址 |
| OperatorUserId | BIGINT | 是 | FK Users | 操作人；系统节点可空 |
| OperatorType | TINYINT | 否 | 1 | 1司机、2货主、3管理员、4系统 |
| Description | NVARCHAR(1000) | 是 | NULL | 节点说明 |
| SupersedesNodeId | BIGINT | 是 | FK自身 | 被本节点更正/替代的节点 |
| AttachmentCount | INT | 否 | 0 | 附件数量冗余值，事务维护 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

NodeType：1开始运输、2到达装货地、3开始装货、4装货完成、5已发车、6运输途中、7到达目的地、8开始卸货、9卸货完成、10运输结束。索引 `(TransportId, OccurredAt)`、UQ NodeNo；CHECK 坐标范围、坐标同时为空/非空、状态及类型枚举。节点更正/作废通过新增记录或状态变更并审计，禁止无痕覆盖；如采用状态变更，必须保留原值审计。

### 4.5 TransportNodeAttachments（运输节点附件）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| TransportNodeRecordId | BIGINT | 否 | FK TransportNodeRecords | 节点 ID |
| FileId | BIGINT | 否 | FK FileRecords | 文件 ID |
| AttachmentType | TINYINT | 否 | 1 | 1现场照片、2装货凭证、3到达照片、4其他 |
| SortOrder | INT | 否 | 0 | 排序 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

唯一索引 `(TransportNodeRecordId, FileId)`；索引 FileId；CHECK AttachmentType、SortOrder>=0。解绑不等于物理删除文件。

### 4.6 TransportLocationRecords（GPS 定位记录）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| TransportId | BIGINT | 否 | FK Transports | 运输 ID |
| DriverId | BIGINT | 否 | FK Drivers | 上报司机 |
| VehicleId | BIGINT | 是 | FK Vehicles | 当前车辆 |
| Latitude | DECIMAL(10,7) | 否 | — | 纬度 |
| Longitude | DECIMAL(10,7) | 否 | — | 经度 |
| Accuracy | DECIMAL(10,2) | 是 | NULL | 定位精度（米） |
| Altitude | DECIMAL(10,2) | 是 | NULL | 海拔（米） |
| Speed | DECIMAL(10,2) | 是 | NULL | 速度，单位统一为 km/h |
| Direction | DECIMAL(6,2) | 是 | NULL | 方向角 0..360 |
| GpsOccurredAt | DATETIME2(3) | 否 | — | 设备采集时间 |
| ReceivedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 服务端接收时间 |
| LocationSource | TINYINT | 否 | 1 | 1移动端 GPS、2其他经批准来源 |
| UploadStatus | TINYINT | 否 | 1 | 1有效、2重复、3异常隔离 |
| DeviceIdentifier | VARCHAR(128) | 是 | NULL | 设备标识摘要，不存不必要硬件标识明文 |
| ConsentVersion | VARCHAR(32) | 否 | — | 用户授权文本版本 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

索引 `(TransportId, GpsOccurredAt)`、`(DriverId, GpsOccurredAt)`；可增加 `(TransportId, ReceivedAt)` 支持补传排查。CHECK 坐标/精度/速度/方向范围。只允许在运输业务有效期间、司机已授权且当前承运身份匹配时采集；运输结束或授权撤回后停止。保留采集时间与接收时间，原始记录不允许普通修改/删除。GPS 保留期限须在上线前结合适用隐私法规和业务必要性确定；V1.0 使用 SQL Server 普通表，不引入时序数据库。

## 5. DB11 签收与运输异常（5 张）

### 5.1 ReceiptRecords（签收记录）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ReceiptNo | VARCHAR(32) | 否 | UQ | 签收编号 |
| OrderId | BIGINT | 否 | FK Orders | 订单 ID |
| TransportId | BIGINT | 否 | FK Transports | 运输 ID |
| ReceiptResult | TINYINT | 否 | — | 1正常、2部分、3拒绝签收 |
| ReceiptStatus | TINYINT | 否 | 0 | 0待货主确认、1已确认、2有争议、3已撤销 |
| IsCurrent | BIT | 否 | 1 | 当前签收版本 |
| ReceiverNameEncrypted | VARBINARY(MAX) | 是 | NULL | 签收人姓名密文 |
| ReceiverPhoneEncrypted | VARBINARY(MAX) | 是 | NULL | 签收人电话密文 |
| ReceiverType | TINYINT | 否 | — | 1本人、2委托收货人、3其他 |
| ReceiverUserId | BIGINT | 是 | FK Users | 平台用户收货人，可空 |
| ReceiverRelation | NVARCHAR(100) | 是 | NULL | 与收货主体关系说明 |
| ExpectedPackageCount | INT | 是 | NULL | 预期件数 |
| ActualReceivedCount | INT | 否 | 0 | 实收件数 |
| DamagedCount | INT | 否 | 0 | 破损件数 |
| MissingCount | INT | 否 | 0 | 缺失件数 |
| RejectedCount | INT | 否 | 0 | 拒收件数 |
| Description | NVARCHAR(1000) | 是 | NULL | 签收说明/差异说明 |
| ReceivedAt | DATETIME2(3) | 是 | NULL | 实际签收时间 |
| ReportedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 上报时间 |
| Latitude/Longitude | DECIMAL(10,7) | 是 | NULL | 签收位置 |
| SubmittedByUserId | BIGINT | 否 | FK Users | 提交人 |
| ConfirmedByUserId | BIGINT | 是 | FK Users | 货主确认人 |
| ConfirmedAt | DATETIME2(3) | 是 | NULL | 货主确认时间 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

过滤唯一索引 `(OrderId) WHERE IsCurrent=1`；另建议 `(TransportId) WHERE IsCurrent=1`；索引 `(ReceiptStatus, ReportedAt)`。CHECK 结果/状态枚举、所有件数非负、坐标范围。多次签收提交通过 IsCurrent 保留历史；撤销旧记录和创建新记录同事务执行。正常签收且确认后方可完成订单；部分/拒绝签收进入异常协商，不自动完成。数量字段代表各自业务分类，不应未经口径定义直接相加。

### 5.2 ReceiptAttachments（签收附件）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ReceiptId | BIGINT | 否 | FK ReceiptRecords | 签收记录 |
| FileId | BIGINT | 否 | FK FileRecords | 文件 |
| AttachmentType | TINYINT | 否 | 1 | 1现场照片、2交付照片、3签收单、4收货凭证、5其他 |
| SortOrder | INT | 否 | 0 | 排序 |
| Description | NVARCHAR(300) | 是 | NULL | 附件说明 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

唯一 `(ReceiptId, FileId)`；索引 FileId；CHECK 类型、排序非负。

### 5.3 TransportExceptions（运输异常主表）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ExceptionNo | VARCHAR(32) | 否 | UQ | 异常编号 |
| OrderId | BIGINT | 否 | FK Orders | 订单 |
| TransportId | BIGINT | 否 | FK Transports | 运输 |
| ReceiptId | BIGINT | 是 | FK ReceiptRecords | 相关签收记录 |
| ExceptionType | TINYINT | 否 | — | 异常类型 |
| ExceptionLevel | TINYINT | 否 | 1 | 1一般、2重要、3严重、4紧急 |
| ExceptionStatus | TINYINT | 否 | 0 | 0待处理、1处理中、2协商中、3待确认、4已解决、5已关闭、6已驳回 |
| ReporterUserId | BIGINT | 否 | FK Users | 上报人 |
| ReporterType | TINYINT | 否 | — | 1货主、2司机、3管理员、4系统 |
| OccurredAt | DATETIME2(3) | 是 | NULL | 异常发生时间 |
| ReportedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 上报时间 |
| Latitude/Longitude | DECIMAL(10,7) | 是 | NULL | 发生位置 |
| Title | NVARCHAR(200) | 否 | — | 异常标题 |
| Description | NVARCHAR(2000) | 否 | — | 异常描述 |
| HandlerUserId | BIGINT | 是 | FK Users | 处理人 |
| HandlerType | TINYINT | 是 | NULL | 1货主、2司机、3管理员、4系统 |
| HandlingResult | TINYINT | 是 | NULL | 处理结果分类，需字典化 |
| HandlingDescription | NVARCHAR(2000) | 是 | NULL | 处理说明 |
| ResolvedAt | DATETIME2(3) | 是 | NULL | 解决时间 |
| IsOrderBlocked | BIT | 否 | 0 | 是否阻止订单完成 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

索引 UQ ExceptionNo、`(OrderId, ExceptionStatus, CreatedAt)`、`(TransportId, ReportedAt)`、`(ExceptionLevel, ExceptionStatus, ReportedAt)`；CHECK 异常类型 1..12（货物信息不符、装货异常、车辆故障、交通事故、货损、丢失、延误、地址异常、联系异常、拒收、数量差异、其他）、等级/状态/坐标枚举。异常处理结果不等于责任认定；关闭后新问题应新建异常；IsOrderBlocked 由明确业务规则控制。

### 5.4 TransportExceptionRecords（异常处理历史）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ExceptionId | BIGINT | 否 | FK TransportExceptions | 异常 ID |
| ActionType | TINYINT | 否 | — | 1上报、2受理、3开始处理、4协商、5提交方案、6确认、7结果更新、8解决、9关闭、10驳回、11补充说明 |
| PreviousStatus | TINYINT | 是 | NULL | 变更前状态 |
| CurrentStatus | TINYINT | 否 | — | 变更后状态 |
| OperatorUserId | BIGINT | 是 | FK Users | 操作人；系统可空 |
| OperatorType | TINYINT | 否 | 4 | 1货主、2司机、3管理员、4系统 |
| ActionDescription | NVARCHAR(1000) | 是 | NULL | 操作说明 |
| HandlingPlan | NVARCHAR(2000) | 是 | NULL | 处理方案 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

索引 `(ExceptionId, CreatedAt)`、`(OperatorUserId, CreatedAt)`；CHECK ActionType、状态和 OperatorType。只追加；主表状态更新与历史记录同事务。

### 5.5 TransportExceptionAttachments（异常附件）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ExceptionId | BIGINT | 否 | FK TransportExceptions | 异常 ID |
| ExceptionRecordId | BIGINT | 是 | 复合 FK | 关联某条处理记录，可空表示主异常附件 |
| FileId | BIGINT | 否 | FK FileRecords | 文件 ID |
| AttachmentType | TINYINT | 否 | 1 | 1现场照片、2凭证、3沟通材料、4其他 |
| SortOrder | INT | 否 | 0 | 排序 |
| Description | NVARCHAR(300) | 是 | NULL | 说明 |
| UploadedByUserId | BIGINT | 否 | FK Users | 上传人 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

唯一索引 `(ExceptionId, ExceptionRecordId, FileId)` 需注意 SQL Server NULL 唯一语义；建议分别建立主异常附件和处理记录附件过滤唯一索引，或以显式 AttachmentScope 规避 NULL 冲突。通过复合外键 `(ExceptionRecordId, ExceptionId)` 引用处理记录的唯一候选键，保证处理记录属于同一异常。解绑不物理删除文件。

## 6. DB12 消息中心（5 张）

### 6.1 Notifications（通知主表）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| NotificationNo | VARCHAR(32) | 否 | UQ | 通知编号 |
| NotificationType | TINYINT | 否 | — | 1业务通知、2系统公告、3系统消息 |
| NotificationCategory | TINYINT | 否 | — | 1账户、2货源、3报价、4订单、5运输、6签收、7异常、8公告 |
| Title | NVARCHAR(200) | 否 | — | 标题 |
| Content | NVARCHAR(4000) | 否 | — | 正文渲染结果，不含不必要敏感信息 |
| Summary | NVARCHAR(500) | 是 | NULL | 摘要 |
| Priority | TINYINT | 否 | 1 | 1普通、2重要、3紧急 |
| BusinessType | VARCHAR(50) | 是 | NULL | 业务类型 |
| BusinessId | BIGINT | 是 | NULL | 业务主键，应用层按类型校验权限 |
| BusinessNo | VARCHAR(32) | 是 | NULL | 业务编号 |
| RelatedUserId | BIGINT | 是 | FK Users | 相关用户 |
| RelatedOrganizationId | BIGINT | 是 | FK Organizations | 相关企业 |
| SenderUserId | BIGINT | 是 | FK Users | 发送人；系统可空 |
| SenderType | TINYINT | 否 | 4 | 1用户、2管理员、3企业、4系统 |
| TemplateId | BIGINT | 是 | FK NotificationTemplates | 模板来源 |
| SourceEventId | VARCHAR(64) | 是 | NULL | 来源事件幂等标识 |
| SourceEventType | VARCHAR(64) | 是 | NULL | 来源事件类型，参与幂等键 |
| PublishedAt | DATETIME2(3) | 是 | NULL | 发布时间 |
| ExpiredAt | DATETIME2(3) | 是 | NULL | 过期时间 |
| NotificationStatus | TINYINT | 否 | 0 | 0草稿、1已发布、2已撤销、3已过期 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |

索引 UQ NotificationNo、`(NotificationStatus, PublishedAt)`、`(BusinessType, BusinessId)`；幂等唯一范围应为 `(SourceEventType, SourceEventId, NotificationType)` 且对非空事件标识使用过滤唯一索引。通知主表一条记录可面向多个用户，通过 UserNotifications 分发；链接打开时重新校验业务数据权限。

### 6.2 UserNotifications（用户通知关联）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| NotificationId | BIGINT | 否 | FK Notifications | 通知 |
| UserId | BIGINT | 否 | FK Users | 接收用户 |
| DeliveryStatus | TINYINT | 否 | 0 | 0待生成、1已生成、2已失效 |
| ReadStatus | TINYINT | 否 | 0 | 0未读、1已读 |
| ReadAt | DATETIME2(3) | 是 | NULL | 阅读时间 |
| IsPinned | BIT | 否 | 0 | 是否置顶 |
| IsArchived | BIT | 否 | 0 | 是否归档 |
| IsDeleted | BIT | 否 | 0 | 用户侧软删除 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |

唯一 `(NotificationId, UserId)`；索引 `(UserId, ReadStatus, CreatedAt)`、`(UserId, IsArchived, CreatedAt)`。重试/重新生成不重置已读状态；用户删除只影响关联，不删除通知主记录。

### 6.3 NotificationTemplates（通知模板）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| TemplateCode | VARCHAR(64) | 否 | — | 模板编码 |
| TemplateName | NVARCHAR(100) | 否 | — | 模板名称 |
| NotificationType | TINYINT | 否 | — | 通知类型 |
| TitleTemplate | NVARCHAR(200) | 否 | — | 标题模板 |
| ContentTemplate | NVARCHAR(4000) | 否 | — | 正文模板 |
| TemplateVersion | INT | 否 | 1 | 模板版本 |
| TemplateStatus | TINYINT | 否 | 0 | 0停用、1启用 |
| Description | NVARCHAR(500) | 是 | NULL | 说明 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| CreatedBy/UpdatedBy | BIGINT | 是 | FK Users | 操作人 |

唯一 `(TemplateCode, TemplateVersion)`；索引 `(TemplateCode, TemplateStatus)`。模板变量必须白名单校验；已发布通知保存渲染后的标题和正文，不因模板升级而变化。

### 6.4 NotificationDeliveryRecords（通知投递记录）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| NotificationId | BIGINT | 否 | FK Notifications | 通知 |
| UserNotificationId | BIGINT | 否 | FK UserNotifications | 用户通知 |
| UserId | BIGINT | 否 | FK Users | 接收用户 |
| ChannelType | TINYINT | 否 | 1 | 1站内、2短信、3邮件、4微信、5其他 |
| DeliveryStatus | TINYINT | 否 | 0 | 0待发送、1发送中、2成功、3失败、4等待重试、5取消 |
| AttemptCount | INT | 否 | 0 | 已尝试次数 |
| MaxAttemptCount | INT | 否 | 5 | 最大尝试次数 |
| ProviderMessageId | VARCHAR(128) | 是 | NULL | 外部渠道消息 ID |
| ErrorCode | VARCHAR(64) | 是 | NULL | 错误码 |
| ErrorMessage | NVARCHAR(1000) | 是 | NULL | 脱敏错误信息 |
| ScheduledAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 计划发送时间 |
| SentAt | DATETIME2(3) | 是 | NULL | 成功发送时间 |
| NextRetryAt | DATETIME2(3) | 是 | NULL | 下次重试时间 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |

幂等唯一索引 `(UserNotificationId, ChannelType)`，重试更新同一投递任务而不是无限新增；索引 `(DeliveryStatus, NextRetryAt)`、`(UserId, ChannelType, DeliveryStatus)`；CHECK 次数非负、最大次数大于 0、状态枚举。外部渠道失败不得回滚核心业务事务。

### 6.5 UserNotificationSettings（用户通知设置）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| UserId | BIGINT | 否 | FK Users | 用户 |
| NotificationCategory | TINYINT | 否 | — | 1账户、2货源、3报价、4订单、5运输、6签收、7异常、8公告 |
| ChannelType | TINYINT | 否 | 1 | 1站内、2短信、3邮件、4微信、5其他 |
| IsEnabled | BIT | 否 | 1 | 是否启用 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |

唯一 `(UserId, NotificationCategory, ChannelType)`；CHECK 枚举。未设置采用平台默认；站内默认开启；账户安全和重要交易通知不得被普通偏好全部关闭。

## 7. DB13 系统管理与基础设施（10 张）

### 7.1 SystemConfigurations（系统配置）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ConfigKey | VARCHAR(128) | 否 | — | 配置键 |
| ConfigName | NVARCHAR(100) | 否 | — | 配置名称 |
| ConfigValue | NVARCHAR(MAX) | 是 | NULL | 配置值；敏感值加密后存储 |
| ValueType | TINYINT | 否 | 1 | 1字符串、2整数、3小数、4布尔、5JSON |
| ConfigGroup | VARCHAR(64) | 否 | — | 配置分组 |
| ScopeType | TINYINT | 否 | 1 | 1全局、2企业、3用户 |
| ScopeId | BIGINT | 否 | 0 | 全局固定使用 0；企业/用户范围为对应主体 ID，不使用 NULL 表示全局 |
| IsEncrypted | BIT | 否 | 0 | 是否加密 |
| EncryptionKeyVersion | VARCHAR(32) | 是 | NULL | 密钥版本 |
| IsEnabled | BIT | 否 | 1 | 是否启用 |
| Description | NVARCHAR(500) | 是 | NULL | 说明 |
| Version | INT | 否 | 1 | 配置版本 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| CreatedBy/UpdatedBy | BIGINT | 是 | FK Users | 操作人 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

唯一 `(ConfigKey, ScopeType, ScopeId)`；CHECK ValueType/ScopeType、Version>0。敏感值必须加密并记录密钥版本；密钥本身不得存入同一配置表；配置读取按管理权限授权并审计。

### 7.2 FileRecords（文件元数据）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| FileNo | VARCHAR(32) | 否 | UQ | 文件编号 |
| OriginalFileName | NVARCHAR(255) | 否 | — | 原始文件名，展示时编码处理 |
| StoredFileName | VARCHAR(255) | 否 | — | 存储文件名 |
| FileExtension | VARCHAR(20) | 是 | NULL | 扩展名 |
| ContentType | VARCHAR(128) | 否 | — | MIME 类型 |
| FileSize | BIGINT | 否 | — | 字节数 |
| FileHash | VARCHAR(128) | 否 | — | 文件哈希 |
| StorageProvider | VARCHAR(32) | 否 | — | 本地/对象存储提供方 |
| StorageContainer | NVARCHAR(128) | 是 | NULL | 容器/桶 |
| StorageKey | NVARCHAR(512) | 否 | UQ | 存储定位键 |
| FileCategory | TINYINT | 否 | — | 业务文件分类 |
| AccessLevel | TINYINT | 否 | 1 | 1私有、2受控共享、3公开（仅允许明确公开资源） |
| UploadUserId | BIGINT | 否 | FK Users | 上传用户 |
| UploadOrganizationId | BIGINT | 是 | FK Organizations | 上传企业 |
| UploadIp | VARCHAR(45) | 是 | NULL | 上传 IP |
| ScanStatus | TINYINT | 否 | 0 | 0待扫描、1通过、2失败、3扫描中 |
| EncryptionStatus | TINYINT | 否 | 0 | 0未加密、1已加密 |
| FileStatus | TINYINT | 否 | 0 | 0待处理、1可用、2隔离、3待删除、4已删除 |
| UploadedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 上传时间 |
| DeletedAt | DATETIME2(3) | 是 | NULL | 删除标记时间 |
| DeletedBy | BIGINT | 是 | FK Users | 删除操作人 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

唯一 FileNo；存储定位唯一范围按 StorageProvider + StorageContainer + StorageKey 复合键落实（StorageContainer 可空语义需在 DDL 前规范化）；索引 `(UploadUserId, UploadedAt)`、`(FileStatus, ScanStatus, UploadedAt)`、FileHash。CHECK FileSize>=0、状态/访问级别枚举。普通下载要求 FileStatus=可用 且 ScanStatus=通过，并重新校验业务对象权限；解除关联不代表物理删除，清理任务须检查全部业务引用。上传扫描失败进入隔离，不允许普通下载。

### 7.3 OperationAuditRecords（操作审计）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| AuditNo | VARCHAR(32) | 否 | UQ | 审计编号 |
| UserId | BIGINT | 是 | FK Users | 操作用户；系统可空 |
| OrganizationId | BIGINT | 是 | FK Organizations | 操作企业 |
| OperatorType | TINYINT | 否 | 1 | 1用户、2管理员、3系统 |
| ModuleCode | VARCHAR(64) | 否 | — | 模块编码 |
| OperationType | VARCHAR(64) | 否 | — | 操作类型 |
| BusinessType | VARCHAR(64) | 是 | NULL | 业务对象类型 |
| BusinessId | BIGINT | 是 | NULL | 业务对象 ID |
| BusinessNo | VARCHAR(32) | 是 | NULL | 业务编号 |
| OperationDescription | NVARCHAR(500) | 否 | — | 操作说明 |
| BeforeData/AfterData | NVARCHAR(MAX) | 是 | NULL | 脱敏前后摘要，不保存密码/令牌/完整证件密文 |
| ChangedFields | NVARCHAR(MAX) | 是 | NULL | 变更字段清单，可使用受控 JSON |
| IpAddress | VARCHAR(45) | 是 | NULL | IP |
| UserAgent | NVARCHAR(512) | 是 | NULL | 客户端标识 |
| RequestId | VARCHAR(64) | 是 | NULL | 请求追踪 ID |
| ResultStatus | TINYINT | 否 | 1 | 1成功、2失败 |
| FailureReason | NVARCHAR(1000) | 是 | NULL | 脱敏失败原因 |
| OccurredAt | DATETIME2(3) | 否 | — | 事件时间 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 入库时间 |

唯一 AuditNo；索引 `(BusinessType, BusinessId, OccurredAt)`、`(UserId, OccurredAt)`、`(ModuleCode, OccurredAt)`。审计只追加；关键业务审计与业务事务保持一致或通过事务 Outbox 保证最终写入。

### 7.4 LoginAuditRecords（登录审计）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| UserId | BIGINT | 是 | FK Users | 用户 ID，未知用户可空 |
| LoginAccount | NVARCHAR(256) | 是 | NULL | 脱敏登录标识 |
| LoginType | TINYINT | 否 | — | 登录方式 |
| LoginResult | TINYINT | 否 | — | 1成功、2失败、3锁定/拦截 |
| FailureReasonCode | VARCHAR(64) | 是 | NULL | 失败原因码 |
| FailureReason | NVARCHAR(500) | 是 | NULL | 脱敏说明 |
| IpAddress | VARCHAR(45) | 是 | NULL | IP |
| UserAgent | NVARCHAR(512) | 是 | NULL | 客户端标识 |
| DeviceIdentifier | VARCHAR(128) | 是 | NULL | 设备标识摘要 |
| SessionId | BIGINT | 是 | NULL | 会话 ID |
| OccurredAt | DATETIME2(3) | 否 | — | 登录事件时间 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

索引 `(UserId, OccurredAt)`、`(LoginAccount, OccurredAt)`、`(IpAddress, OccurredAt)`、`(LoginResult, OccurredAt)`。不记录密码、验证码、Access/Refresh Token 原文；登录标识按隐私要求脱敏/最小化。

### 7.5 DictionaryTypes（字典类型）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| DictionaryCode | VARCHAR(64) | 否 | UQ | 字典编码 |
| DictionaryName | NVARCHAR(100) | 否 | — | 字典名称 |
| DictionaryGroup | VARCHAR(64) | 是 | NULL | 分组 |
| Description | NVARCHAR(500) | 是 | NULL | 说明 |
| IsSystem | BIT | 否 | 0 | 系统内置标记 |
| IsEnabled | BIT | 否 | 1 | 启用状态 |
| SortOrder | INT | 否 | 0 | 排序 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| CreatedBy/UpdatedBy | BIGINT | 是 | FK Users | 操作人 |

唯一 DictionaryCode；CHECK SortOrder>=0。系统字典不得由普通管理界面删除。

### 7.6 DictionaryItems（字典项）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| DictionaryTypeId | BIGINT | 否 | FK DictionaryTypes | 字典类型 |
| ItemCode | VARCHAR(64) | 否 | — | 项编码 |
| ItemName | NVARCHAR(100) | 否 | — | 项名称 |
| ParentItemId | BIGINT | 是 | 自关联 FK | 父级项 |
| ItemValue | NVARCHAR(500) | 是 | NULL | 扩展值 |
| Description | NVARCHAR(500) | 是 | NULL | 说明 |
| IsDefault | BIT | 否 | 0 | 默认项 |
| IsEnabled | BIT | 否 | 1 | 启用状态 |
| SortOrder | INT | 否 | 0 | 排序 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| CreatedBy/UpdatedBy | BIGINT | 是 | FK Users | 操作人 |

唯一 `(DictionaryTypeId, ItemCode)`；索引 `(DictionaryTypeId, IsEnabled, SortOrder)`、ParentItemId。父子项必须属于同一 DictionaryTypeId，建议通过复合候选键/复合外键保证；防止自引用及循环层级由应用服务校验。已被业务引用的字典项不得物理删除。

### 7.7 AdministrativeRegions（行政区划）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| RegionCode | VARCHAR(20) | 否 | UQ | 行政区划编码 |
| RegionName | NVARCHAR(100) | 否 | — | 名称 |
| ParentRegionCode | VARCHAR(20) | 是 | 自关联 RegionCode | 父级编码 |
| RegionLevel | TINYINT | 否 | — | 1省、2市、3区县或明确扩展级别 |
| FullRegionName | NVARCHAR(300) | 否 | — | 全称路径 |
| ShortName | NVARCHAR(100) | 是 | NULL | 简称 |
| IsEnabled | BIT | 否 | 1 | 是否启用 |
| SortOrder | INT | 否 | 0 | 排序 |
| DataVersion | VARCHAR(32) | 否 | — | 数据版本 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |

唯一 RegionCode；索引 `(ParentRegionCode, SortOrder)`。CHECK 层级枚举；父级层级合法性由导入校验/应用服务验证。行政区划调整不得回写历史订单快照。

### 7.8 BackgroundJobs（后台任务定义）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| JobCode | VARCHAR(64) | 否 | UQ | 任务编码 |
| JobName | NVARCHAR(100) | 否 | — | 任务名称 |
| JobType | TINYINT | 否 | — | 任务类型 |
| HandlerName | VARCHAR(128) | 否 | — | 代码注册处理器名称，不允许任意反射实例化 |
| CronExpression | VARCHAR(128) | 是 | NULL | 定时表达式 |
| JobParameters | NVARCHAR(MAX) | 是 | NULL | 受控 JSON 参数 |
| ExecutionMode | TINYINT | 否 | 1 | 1单实例、2允许并发（需显式许可） |
| MaxRetryCount | INT | 否 | 3 | 最大重试 |
| TimeoutSeconds | INT | 否 | 300 | 超时秒数 |
| IsEnabled | BIT | 否 | 1 | 启用状态 |
| LastExecutedAt | DATETIME2(3) | 是 | NULL | 最近执行时间 |
| NextExecuteAt | DATETIME2(3) | 是 | NULL | 下次执行时间 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

唯一 JobCode；索引 `(IsEnabled, NextExecuteAt)`；CHECK 重试次数非负、超时正数、ExecutionMode 枚举。HandlerName 必须映射到代码白名单；不得把任意用户输入作为可执行类型名。

### 7.9 BackgroundJobExecutionRecords（后台任务执行历史）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| ExecutionNo | VARCHAR(32) | 否 | UQ | 执行编号 |
| JobId | BIGINT | 否 | FK BackgroundJobs | 任务 ID |
| ExecutionStatus | TINYINT | 否 | 0 | 0运行中、1成功、2失败、3超时、4取消 |
| TriggerType | TINYINT | 否 | — | 1定时、2手动、3重试 |
| TriggerUserId | BIGINT | 是 | FK Users | 手动触发人 |
| WorkerIdentifier | VARCHAR(128) | 是 | NULL | Worker 实例标识 |
| AttemptNumber | INT | 否 | 1 | 本次尝试序号 |
| StartedAt | DATETIME2(3) | 否 | — | 开始时间 |
| CompletedAt | DATETIME2(3) | 是 | NULL | 完成时间 |
| DurationMilliseconds | BIGINT | 是 | NULL | 耗时毫秒 |
| ProcessedCount/SuccessCount/FailureCount | BIGINT | 否 | 0 | 处理/成功/失败数 |
| ResultSummary | NVARCHAR(1000) | 是 | NULL | 脱敏摘要 |
| ErrorCode | VARCHAR(64) | 是 | NULL | 错误码 |
| ErrorMessage | NVARCHAR(2000) | 是 | NULL | 脱敏错误信息 |
| CreatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建时间 |

唯一 ExecutionNo；索引 `(JobId, StartedAt)`、`(ExecutionStatus, StartedAt)`；CHECK 计数非负、AttemptNumber>0、完成时间不早于开始时间。每次实际尝试独立留痕。

### 7.10 OutboxMessages（事务发件箱）

| 字段 | SQL 类型 | NULL | 默认/约束 | 说明 |
|---|---|---:|---|---|
| Id | BIGINT IDENTITY(1,1) | 否 | PK | 主键 |
| EventId | VARCHAR(64) | 否 | UQ | 全局事件幂等 ID |
| EventType | VARCHAR(128) | 否 | — | 事件类型 |
| EventVersion | INT | 否 | 1 | 事件版本 |
| AggregateType | VARCHAR(64) | 否 | — | 聚合类型 |
| AggregateId | BIGINT | 否 | — | 聚合主键 |
| AggregateNo | VARCHAR(32) | 是 | NULL | 业务编号 |
| EventPayload | NVARCHAR(MAX) | 否 | — | 最小化、版本化事件载荷，不含明文敏感信息 |
| EventStatus | TINYINT | 否 | 0 | 0待处理、1处理中、2成功、3失败、4死信/终止 |
| Priority | TINYINT | 否 | 1 | 1普通、2高、3紧急 |
| RetryCount | INT | 否 | 0 | 已重试次数 |
| MaxRetryCount | INT | 否 | 10 | 最大重试次数 |
| NextRetryAt | DATETIME2(3) | 是 | NULL | 下次重试时间 |
| LockedAt | DATETIME2(3) | 是 | NULL | 领取时间 |
| LockedBy | VARCHAR(128) | 是 | NULL | Worker 标识 |
| LockExpiresAt | DATETIME2(3) | 是 | NULL | 领取租约过期时间，崩溃恢复关键字段 |
| ProcessedAt | DATETIME2(3) | 是 | NULL | 成功处理时间 |
| LastError | NVARCHAR(2000) | 是 | NULL | 脱敏错误摘要 |
| CreatedAt/UpdatedAt | DATETIME2(3) | 否 | SYSUTCDATETIME() | 创建/更新时间 |
| RowVersion | ROWVERSION | 否 | 系统生成 | 并发令牌 |

唯一 EventId；索引 `(EventStatus, NextRetryAt, Priority)`、`(EventStatus, LockExpiresAt)`、`(AggregateType, AggregateId, CreatedAt)`。事件必须与业务写入同库同事务。Worker 通过原子领取设置 LockedBy/LockedAt/LockExpiresAt；租约过期可重新领取；旧 Worker 不能在租约失效后覆盖新 Worker 结果。消费端按 EventId 幂等，重试采用有上限的退避策略，达到上限进入死信/终止状态并告警。

## 8. 全库跨表不变量与事务边界

1. 一个货源最多一个订单；一个报价最多一个订单；一个订单最多一条运输记录。
2. 一个运输最多一名当前司机、一辆当前车辆；主表投影和当前历史行在同一事务更新。
3. 当前司机与当前车辆的授权关系在运输开始和更换时均需校验有效期。
4. 签收记录允许多版本，但每个订单最多一条当前有效签收记录；撤销/重提同事务处理。
5. 一个订单最多一条活动取消申请；活动标记与订单状态同步维护。
6. 订单、运输、签收、异常分别管理状态；不能以异常状态替代订单状态。
7. 正常签收并经确认方可按规则完成订单；部分/拒收/争议不得被误标为正常完成。
8. GPS 仅在有效运输、司机授权和必要用户授权范围内采集；采集时间与接收时间分别保存。
9. 通知主记录与用户收件关联分离；来源事件幂等不应误阻止同一通知发给多个接收人。
10. 文件访问每次重新授权；文件被有效业务记录引用时不得物理删除。
11. 审计、状态历史和业务流水只追加；敏感字段脱敏或加密，禁止写入 Token/密码原文。
12. Outbox 事件与业务事务原子写入，租约过期可恢复，消费者幂等。

## 9. 仍需在 DDL 前确认的技术细节

- DB01–DB08 逐字段类型、长度、NULL、默认值和索引 INCLUDE 列仍需按完整业务字段字典复核。
- DB09–DB13 字段定义已补充，但实际 DDL 前需统一确认枚举字典、外键删除行为、复合外键、过滤唯一索引和索引容量。
- GPS 数据保留期限、用户授权文本版本及撤回流程需在上线前结合适用隐私法规确认；本工作稿不虚构法定保留天数。
- `TransportExceptionAttachments.ExceptionRecordId` 的 NULL 唯一语义应通过分过滤索引或显式附件范围字段实现。
- 行政区划源数据、字典导入版本和更新策略需要确定数据提供方。
- 文件扫描服务、加密密钥托管、对象存储供应商及部署环境尚未锁定。
- SQL Server 版本/兼容级别、分区策略及生产容量规划需在部署设计阶段确认。

## 10. DDL 生成门槛

- [ ] 全部 54 张表逐字段完成业务复核。
- [ ] 每个外键明确目标、删除行为和级联策略。
- [ ] 每个唯一索引明确过滤条件及 NULL 语义。
- [ ] 每个 CHECK、状态枚举及合法迁移矩阵明确。
- [ ] 敏感字段加密、密钥版本、脱敏和访问控制明确。
- [ ] SQL Server 版本和兼容级别明确。
- [ ] DDL 在目标 SQL Server 执行通过，EF Core 模型映射一致。
- [ ] 并发、事务、权限、文件访问和后台任务集成测试通过。

## V1.0 当前范围决策（第三轮更新）

**本节为当前版本范围的权威约束，优先于本文档中尚未清理的企业组织历史描述。**

- 城际物流平台 V1.0 当前仅按个人用户模式建设；同一用户可同时作为货主和司机。
- 企业组织、企业成员、企业认证、企业级角色授权及企业级业务数据范围暂缓，不纳入 V1.0 当前开发范围。
- 原 DB01–DB13 的 **54 张逻辑表基线继续保留为历史设计目录**；其中 DB02 的 `Organizations`、`OrganizationMembers` 两张表标记为“暂缓”，不计入当前 V1.0 实施范围。因此当前实施范围为 52 张逻辑表，不代表已批准删除 DB02 或重写历史基线。
- DB03 的 Roles、Permissions、UserRoles、RolePermissions 继续保留，但只支持平台级系统角色与个人用户授权；UserRoles 不使用组织/企业授权作用域。司机/货主是业务身份，不是必须授予的系统角色。
- DB05 Vehicles 当前只采用 `OwnerUserId` 个人所有者；`OwnerOrganizationId` 及企业所有者二选一约束不属于 V1.0 当前模型。
- DB06 FreightTargets 当前只支持指定司机目标；企业目标类型及 `OrganizationId` 不属于 V1.0 当前模型。公开货源仍不创建指定目标记录。
- DB13 SystemConfigurations 当前只保留全局和用户两个配置作用域；企业作用域暂缓。字段字典中的旧 ScopeType 编码必须在最终字段字典阶段统一，不能继续把企业作用域作为 V1.0 有效枚举。建议当前编码为 1=全局、2=用户，且全局 ScopeId 固定为 0；如已有数据或迁移脚本依赖旧编码，须在实施前编写显式迁移映射。
- 任何未纳入 V1.0 的企业表/字段不得通过 FK、必填字段、CHECK 或权限校验反向成为个人用户主流程的前置条件。
- 本次范围更新不自动补齐未知字段，不代表 54/52 张表字段字典完整，也不代表 DDL 门槛通过。


## 信息撮合平台 V1.0 字段范围覆盖规则

本节与 `matching-platform-audit-round1.md` 配套，优先于本文早期字段表中尚未清理的企业/综合物流旧描述。

- DB02 Organizations、OrganizationMembers 暂缓，不进入 V1.0 建库。
- DB03 UserRoles 仅为个人用户的平台角色授权；任何 OrganizationId、组织角色或组织范围索引均不属于 V1.0。
- DB05 Vehicles 仅保留个人所有者 OwnerUserId；OwnerOrganizationId 和所有者二选一 CHECK 不属于 V1.0。
- DB06 FreightTargets 仅支持指定司机；企业目标类型、OrganizationId 和企业目标检查均不属于 V1.0。
- DB09–DB11 按轻量级成交后协同设计；持续 GPS、车队调度、TMS 级节点、理赔责任字段不属于 V1.0。
- TransportLocationRecords 为可选/可暂缓表；如首发不启用 GPS，不应因该表字段而引入定位采集或权限前置条件。
- 字段字典中任何历史字段名称仍需区分“历史候选”“V1.0 当前有效”“可选/暂缓”“待恢复”；本节不自动证明历史字段已经恢复。
- 具体逐表范围和 DB09–DB11 字段处置见 `matching-platform-audit-round1.md`。
