# 设计：DB01–DB13 数据库结构定稿

## 1. 总体架构决策

- 一个 SQL Server 数据库，V1.0 采用模块化单体。
- 初期一个 EF Core 主 DbContext，按业务模块组织实体、配置和迁移。
- 主键统一 `BIGINT IDENTITY(1,1)`；业务编号与数据库主键分离。
- 时间统一按 UTC 保存，使用 `DATETIME2(3)`；日期-only 字段按业务需要使用 `DATE`。
- 金额 `DECIMAL(18,2)`；重量/体积 `DECIMAL(18,3)`；经纬度 `DECIMAL(10,7)`。
- 状态和类型字段优先 `TINYINT`；文本编码 `VARCHAR`，面向用户的文本按需使用 `NVARCHAR`。
- 并发令牌使用 SQL Server `ROWVERSION`，EF Core 作为 concurrency token。
- 外键删除默认 `NO ACTION`；订单、报价、运输、签收、异常、审计和其他历史数据禁止级联删除。
- 所有业务表和索引按模块命名；状态枚举在代码中固定定义，不能由后台字典任意改变。

## 2. DB01–DB13 统一逻辑表清单

### DB01–DB03 用户、身份、组织与权限

Users、UserIdentities、UserSessions、Organizations、OrganizationMembers、Roles、Permissions、UserRoles、RolePermissions。

### DB04–DB05 司机与车辆

Drivers、DriverCertificates、DriverAuditRecords、DriverCertificateAuditRecords、Vehicles、VehicleCertificates、VehicleCertificateAuditRecords、DriverVehicles。

### DB06–DB07 货源与报价

Freights、FreightTargets、FreightAttachments、FreightAuditRecords、Quotations、QuotationRecords、QuotationAttachments。

### DB08 订单

Orders、OrderSnapshots、OrderStatusRecords、OrderCancellationRecords。

### DB09–DB10 运输与跟踪

Transports、TransportDriverRecords、TransportVehicleRecords、TransportNodeRecords、TransportNodeAttachments、TransportLocationRecords。

### DB11 签收与异常

ReceiptRecords、ReceiptAttachments、TransportExceptions、TransportExceptionRecords、TransportExceptionAttachments。

### DB12 消息中心

Notifications、UserNotifications、NotificationTemplates、NotificationDeliveryRecords、UserNotificationSettings。

### DB13 系统管理与基础设施

SystemConfigurations、FileRecords、OperationAuditRecords、LoginAuditRecords、DictionaryTypes、DictionaryItems、AdministrativeRegions、BackgroundJobs、BackgroundJobExecutionRecords、OutboxMessages。

合计 54 张逻辑表。ApiRequestLogs 不属于 V1.0 核心业务表，默认由结构化日志系统承载。

## 3. 关键领域关系

- Users 与 Drivers：一对零或一，`Drivers.UserId` 唯一。
- Organizations 与 OrganizationMembers：一对多；`(OrganizationId, UserId)` 唯一。
- Users 与外部身份：一对多；以 Provider、非空 AppScope 和外部身份标识组成唯一键。
- Drivers 与 DriverCertificates：一对多；每种证件最多一条当前版本。
- Vehicles 所有者：OwnerUserId 与 OwnerOrganizationId 恰好一个非空。
- Drivers 与 Vehicles：通过 DriverVehicles 多对多授权，保留多段授权历史。
- Freights 与 Orders：一对零或一，`Orders.FreightId` 唯一。
- Freights 与 FreightTargets/Attachments/AuditRecords：一对多。
- Freights 与 Quotations：一对多；`(FreightId, DriverId)` 唯一，同一司机议价更新同一报价主记录，历史写入 QuotationRecords。
- Orders 与 Quotations：成交报价可关联一个订单；`Orders.QuotationId` 允许 NULL，非空值唯一，以支持固定价直接接单。
- Orders 与 OrderSnapshots：一对一，快照创建后原则上不可修改。
- Orders 与 Transports：一对零或一，`Transports.OrderId` 唯一。
- Transports 与运输司机/车辆历史、节点、定位：一对多；每条运输最多一条当前司机关系和一条当前车辆关系。
- Orders 与当前签收：每单最多一条当前签收记录，旧记录保留为历史。
- Notifications 与 UserNotifications：一对多；每通知每用户一条关联。
- FileRecords 与各业务附件关联表：一对多；附件表仅保存 FileId 和业务关联，不复制文件内容。
- BackgroundJobs 与 BackgroundJobExecutionRecords：一对多。

## 4. 必须实现的约束与修订

### 4.1 身份、组织和权限

- 用户登录标识唯一，认证凭据不保存明文。
- UserIdentities 以提供方、应用/租户命名空间和外部身份标识共同唯一；AppScope 规范化为非空值，避免 NULL 唯一索引歧义。
- UserRoles、RolePermissions 和 OrganizationMembers 建立关联唯一约束。
- 企业角色授权必须同时校验成员有效状态和组织范围。

### 4.2 司机、车辆和授权

- `Drivers.UserId` 唯一。
- DriverCertificates、VehicleCertificates 通过 `IsCurrent` 和过滤唯一索引限制每种证件最多一个当前版本。
- Vehicles 使用 CHECK 保证个人所有者与企业所有者恰好一个非空。
- DriverVehicles 保留授权历史；当前授权关系建立过滤唯一索引。授权时间区间不得重叠，应用服务必须在事务内使用 SERIALIZABLE 或等效锁定策略校验并发写入。

### 4.3 货源、报价和订单

- FreightNo、QuotationNo、OrderNo 唯一。
- FreightTargets 的 TargetType 与 DriverId/OrganizationId 必须二选一，并使用 CHECK；同一目标对象不能重复添加。
- Orders.FreightId 唯一；Orders.QuotationId 非空时唯一，使用过滤唯一索引。
- 成交事务校验货源/报价状态、有效期和货主权限；条件更新货源状态，创建订单及快照，写入状态历史，失效其他报价，并在同一事务写入 OutboxMessages。
- 取消申请保留多条历史；OrderCancellationRecords 增加 IsActive，`OrderId WHERE IsActive = 1` 过滤唯一索引限制每单最多一条活动申请。
- 已完成订单不得取消；运输开始后的取消走双方协商流程。

### 4.4 运输、签收与异常

- `Transports.OrderId` 唯一。
- TransportDriverRecords 和 TransportVehicleRecords 使用 IsCurrent 过滤唯一索引限制当前司机/车辆唯一。
- Transports.ActualDriverId/ActualVehicleId 作为当前关系投影；更新主表投影与历史记录必须在同一事务完成。进入运输中前必须有有效车辆并完成授权校验。
- TransportNodeRecords 保留节点历史；节点更正/作废采用新增更正记录或明确状态，不覆盖原始事实。
- ReceiptRecords 支持历史重提，增加 IsCurrent；`OrderId WHERE IsCurrent = 1` 过滤唯一索引限制当前签收唯一。撤销并重提必须在同一事务完成。
- 部分签收、拒绝签收或阻止完成的异常未解决时，不得将订单标记为无异常正常完成。
- 订单状态、运输状态和异常状态分别管理。

### 4.5 消息与文件

- Notifications 来源事件幂等键采用来源事件标识 + 通知类型/业务键，不对 SourceEventId 单列做全局唯一。
- UserNotifications `(NotificationId, UserId)` 唯一。
- NotificationTemplates `(TemplateCode, TemplateVersion)` 唯一。
- UserNotificationSettings `(UserId, NotificationCategory, ChannelType)` 唯一。
- FileRecords 存储元数据，不存储文件二进制；StorageProvider + StorageContainer + StorageKey 唯一。
- FileHash 用于完整性/重复提示，不做全局唯一。
- FileStatus：0 上传中/待处理、1 可用、2 隔离、3 待删除、4 已物理删除、5 上传失败；ScanStatus 独立记录扫描结果。
- 下载时重新校验业务对象权限；文件被有效业务引用时不得直接物理删除。

### 4.6 系统配置、审计、字典和行政区划

- SystemConfigurations `(ConfigKey, ScopeType, ScopeId)` 唯一；平台级 ScopeId 固定为 0。敏感配置加密，密钥不得存放在同一配置表。
- OperationAuditRecords 只追加；BeforeData/AfterData 仅保存白名单字段摘要，敏感字段不得写入。
- LoginAuditRecords 不保存密码、Token、验证码或未经保护的完整敏感账号；必要的检索使用脱敏值或 HMAC 摘要。
- DictionaryItems 的父项必须属于同一 DictionaryType；每个字典类型最多一个启用默认项。
- AdministrativeRegions.RegionCode 唯一，ParentRegionCode 关联同表；历史订单地址快照不随行政区划更新而改变。

### 4.7 后台任务与 Outbox

- BackgroundJobs 仅保存受控任务定义；HandlerName 必须映射到代码注册的白名单处理器。
- BackgroundJobExecutionRecords 每次实际执行单独记录，保留执行状态、耗时、处理数量和错误摘要。
- OutboxMessages.EventId 唯一；业务数据写入与 Outbox 事件写入在同一数据库事务提交。
- Outbox 领取使用原子条件更新/锁定；包含 LockedBy、LockedAt 和 LockExpiresAt 租约信息，租约过期可重新领取。
- 旧 Worker 不能在租约过期后覆盖新 Worker 的处理结果；状态更新需带状态/租约并发条件。
- 消费处理必须幂等；V1.0 同库模块化单体先通过业务唯一约束和事务内幂等实现，不单独引入 Inbox 表。
- 事件载荷只放必要业务标识和非敏感信息，不放密码、令牌、身份证明文和完整敏感地址。

## 5. 索引与查询原则

- 唯一业务关系使用唯一约束/唯一索引兜底。
- 高频列表按等值过滤列、排序列设计组合索引；按实际查询增加 INCLUDE 列。
- 外键索引按关联查询和删除/更新检查路径评估，不机械重复创建。
- 历史表按业务主键 + 时间建立索引；分页排序必须稳定。
- GPS、通知投递、审计和任务执行表需定义保留策略。
- 过滤唯一索引必须明确 NULL 和当前记录语义；索引过滤条件应采用 SQL Server 支持的简单谓词表达。

## 6. 事务边界

### 货源成交

一个事务内完成：校验货源/报价/权限 → 条件更新货源为成交 → 接受选中报价 → 创建订单与快照 → 写订单状态历史 → 其他报价失效并写历史 → 写 Outbox 事件 → 提交。

### 司机车辆授权变更

一个事务内完成授权区间冲突检查、旧关系结束、新关系新增和相关审计；使用可防止并发重叠的隔离/锁定策略。

### 当前司机/车辆更换

一个事务内结束旧当前记录、新增当前记录、更新 Transports 当前投影并写审计。

### 签收撤销与重提

一个事务内撤销旧当前记录、清除旧 IsCurrent、新增新签收记录并写必要审计/事件。

### Outbox 事件处理

领取事件时原子设置处理中状态和租约；处理成功后条件更新为完成；失败时记录错误并设置下一次重试时间；超过最大重试次数后进入失败终态。

## 7. 安全与隐私

- 身份证、完整电话、详细地址和联系人信息按字段级权限加密/脱敏。
- 密钥通过安全配置/密钥管理方式提供，不与密文放在同一业务表。
- 日志、审计和 Outbox 不记录认证凭据及敏感明文。
- 文件下载必须重新校验业务访问权限。
- GPS 仅在运输期间、司机授权范围内采集；运输结束后停止。保留期限在正式上线前按隐私和法规要求确定。
- 登录审计、操作审计、GPS、通知和任务执行数据需有明确保留/归档策略。

## 8. V1.0 明确不做

- 独立 API 请求日志数据库表，默认使用结构化日志系统。
- 独立 Inbox/消费者收件箱表；跨进程消息消费者出现时再评估。
- GPS 分区表、独立时序数据库或轨迹服务。
- 独立消息代理、通用工作流引擎和复杂分布式调度平台。
- 文件全生命周期版本平台和跨区域存储体系。

## 9. 进入 SQL DDL 前的待确认事项

- 按完整字段字典逐列核验字段类型、长度、可空、默认值和注释。
- 确认 SQL Server 目标版本和兼容级别。
- 完成所有外键、CHECK、唯一索引、过滤唯一索引和查询索引清单。
- 完成 GPS、审计、登录记录、通知和任务执行记录保留策略。
- 完成 EF Core Fluent API 映射和迁移命名规则。
- 对成交、取消、授权、签收重提、Outbox 领取编写并发集成测试。

## 10. 验证边界

本设计文档是逻辑结构基线。当前未生成 DDL、未运行 EF Core 迁移、未连接目标 SQL Server、未执行 OpenSpec CLI 校验或数据库集成测试。后续实施必须如实记录命令和结果。


## 字段字典工作稿

DB01–DB13 的 54 张逻辑表目录、全局 SQL Server 字段类型规范、核心业务不变量及 SQL DDL 生成门槛见同目录 `database-field-dictionary.md`。该文件当前为工作稿，未完成逐列核对前不得作为正式 DDL 输入。


## DB09–DB13 模块补充设计（本轮完成）

### DB09–DB10 运输与跟踪

六张表：`Transports`、`TransportDriverRecords`、`TransportVehicleRecords`、`TransportNodeRecords`、`TransportNodeAttachments`、`TransportLocationRecords`。

- `Transports.OrderId` 唯一，确保一订单一运输；运输状态独立于订单和异常状态。
- 主表 `ActualDriverId`、`ActualVehicleId` 是当前承运关系投影；历史表以 `IsCurrent` 过滤唯一索引保证每条运输最多一名当前司机/一辆当前车辆。主表投影、旧历史结束、新历史插入必须同事务。
- 运输开始前必须确定车辆并校验车辆审核、车辆要求和司机车辆授权有效性。车辆可在准备阶段暂空。
- 运输节点包括运输开始、到达装货地、开始装货、装货完成、发车、途中、到达目的地、开始卸货、卸货完成、运输结束。节点更正/作废必须留痕。
- GPS 记录分离设备采集时间与服务端接收时间；仅在有效运输期间且司机具备运输权限、已完成必要定位授权时采集。运输结束/授权撤回后停止采集。V1.0 使用 SQL Server 普通表，保留期限在上线前按适用隐私法规确定。

### DB11 签收与运输异常

五张表：`ReceiptRecords`、`ReceiptAttachments`、`TransportExceptions`、`TransportExceptionRecords`、`TransportExceptionAttachments`。

- 签收结果（正常/部分/拒绝）与签收处理状态（待确认/已确认/有争议/已撤销）分离。
- `ReceiptRecords.IsCurrent` + `OrderId WHERE IsCurrent=1` 过滤唯一索引允许历史签收版本和撤销后重提；每订单最多一条当前签收。可同步对 TransportId 建当前签收唯一约束。
- 正常签收且货主确认后方可按业务规则完成订单；部分签收、拒绝签收或争议必须进入异常协商，拒绝签收不等于取消订单。
- 异常状态独立于订单/运输状态；异常处理结果不自动构成责任认定；已关闭异常后新问题新建异常记录。
- 异常附件可关联异常主记录或某条处理记录；通过复合外键保证处理记录归属相同异常，NULL 唯一索引采用分过滤索引或显式范围字段处理。

### DB12 消息中心

五张表：`Notifications`、`UserNotifications`、`NotificationTemplates`、`NotificationDeliveryRecords`、`UserNotificationSettings`。

- 通知正文主记录与用户收件关联分离，一条通知可分发给多个用户；每用户每通知一条关联记录。
- 通知来源幂等键按 `SourceEventType + SourceEventId + NotificationType` 组合，避免多接收人重复生成通知正文，也避免同一事件产生不同通知类型时误冲突。
- 用户已读/归档/删除只作用于用户关联；重试或重新生成不重置已读状态。
- 外部渠道投递失败不影响核心业务事务；同一用户通知+渠道保持一个投递任务，重试更新该任务。
- 模板变量白名单校验；通知发布时保存渲染后的正文；业务链接打开时重新执行权限校验。账户安全和重要交易通知不得被普通偏好全部关闭。

### DB13 系统管理与基础设施

十张表：`SystemConfigurations`、`FileRecords`、`OperationAuditRecords`、`LoginAuditRecords`、`DictionaryTypes`、`DictionaryItems`、`AdministrativeRegions`、`BackgroundJobs`、`BackgroundJobExecutionRecords`、`OutboxMessages`。

- 配置作用域唯一键为 ConfigKey + ScopeType + ScopeId；敏感配置加密并保存密钥版本，密钥本身不与密文同表存放。
- 文件元数据与物理内容分离；文件状态与安全扫描状态分离。未扫描通过或已隔离文件不可普通下载；每次下载重新授权；清理前检查所有业务引用。
- 操作审计、登录审计只追加；不得保存密码、验证码、Token 原文；敏感字段脱敏。
- 字典类型编码唯一，字典项按类型+编码唯一；父子项必须属于同一字典类型。已被业务引用的字典项不物理删除。
- 行政区划以 RegionCode 唯一；历史订单快照不因区划数据更新而改变。
- 后台任务 HandlerName 只能映射代码注册白名单，禁止任意反射执行。
- Outbox 与业务事务同库同事务写入；EventId 唯一；使用 LockExpiresAt 租约支持 Worker 崩溃恢复；消费端幂等，重试有上限并可进入死信/终止状态。

### V1.0 明确不引入

不新增独立 GPS 时序数据库、独立消息代理、通用工作流引擎或强制 API 请求日志数据库表；不改变模块化单体和平台非承运定位。

## 第二轮统一复核补充决策与待定项

- 当前表清单继续采用 54 张基线；DB13 保持 10 张表。近期九表对话方案与该基线冲突，未获得明确批准前不得替换。具体差异见 `field-audit-round2.md`。
- `SystemConfigurations` 沿用 `ScopeType=1/2/3`（全局/企业/用户），全局 `ScopeId=0` 的既有字段字典定义；不混用 `ScopeId=NULL` 方案。
- `FileRecords` 存储定位按 `StorageProvider + StorageContainer + StorageKey` 复合范围设计；`FileHash` 不全局唯一。上传阶段哈希是否可空须与文件上传状态机统一。
- 通知幂等键采用来源事件类型、来源事件 ID 和通知类型；投递任务按通知、用户和渠道建立幂等范围。当前投递表按可重试任务聚合记录理解，不宣称具备完整逐次尝试历史。
- Outbox 领取增加租约所有权 fencing token 或等效代次校验，防止过期 Worker 覆盖新 Worker 结果。
- DB01–DB08 的原始字段资料仍不完整；不得由实现人员根据摘要补造字段。DDL 门槛保持不通过。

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


---

# 信息撮合平台 V1.0 范围复核记录

## 1. 复核依据与结论

本次复核以“城际物流平台 V1.0 第一阶段仅建设信息撮合平台”为业务前提。平台的核心价值是连接个人货主与司机，提供货源信息发布、审核、检索、报价/接单、成交确认和交易双方的信息协同。平台不作为承运主体。

**结论：保留撮合成交后的轻量级订单、运输节点、签收和异常信息记录；不将其扩展为完整物流运营系统。** 因此，不能简单删除 DB08–DB11，也不能把所有运输相关能力都视为 V1.0 的完整运输执行功能。

## 2. V1.0 功能边界

| 能力 | V1.0 处理 | 边界 |
|---|---|---|
| 个人用户注册、登录、资料 | 纳入 | 不依赖企业组织 |
| 司机档案、证件及审核 | 纳入 | 作为司机参与撮合的资格控制 |
| 车辆档案、证件及司机授权 | 纳入基础能力 | 用于核验司机报价/成交及实际承运信息；不做车队管理 |
| 货源发布、审核、公开/指定司机 | 纳入 | 不支持企业目标 |
| 货源检索、筛选、详情 | 纳入 | 敏感联系方式和精确地址按授权展示 |
| 报价、议价、接单、货主确认 | 纳入 | 记录交易确认，不由平台承担运输合同 |
| 订单及成交快照 | 纳入 | 作为双方成交信息记录 |
| 订单状态历史 | 纳入 | 只记录撮合成交及基本履约状态 |
| 运输关键节点 | 纳入轻量级 | 人工/业务事件更新，不做调度 |
| GPS 位置 | 可选、受授权 | 不持续追踪，不接车载设备，不做轨迹运营 |
| 签收信息 | 纳入轻量级 | 记录结果、凭证和双方确认 |
| 运输异常 | 纳入轻量级 | 记录上报和协商进展，不做事故责任认定/保险理赔 |
| 站内消息、通知 | 纳入 | 服务于撮合、成交和过程协同 |
| 文件、审计、字典、后台任务、Outbox | 纳入基础设施 | 按实际业务必要性实施 |
| 企业组织、企业成员、企业角色 | 暂缓 | DB02 不进入当前实施 |
| 平台承运、统一收款、资金托管、司机结算 | 排除 | 交易双方直接交易 |
| 拼货、拆单、车队调度、运力排班 | 排除 | 不属于信息撮合平台 |
| 完整 TMS、运输成本核算、复杂财务理赔 | 排除 | 不属于 V1.0 |
| 强制车载 GPS、持续轨迹监控、电子围栏、路线优化 | 排除 | 不作为撮合交易前置条件 |
| 复杂 AI 智能调度/推荐 | 排除 | 不进入首期范围 |

## 3. 数据库模块复核方向

| 数据库模块 | 撮合平台复核重点 |
|---|---|
| DB01 用户认证 | 个人账户、外部身份、会话安全；无企业前置条件 |
| DB02 企业组织 | 暂缓，不纳入 V1.0 实施 |
| DB03 角色权限 | 仅平台后台 RBAC；货主/司机为业务身份 |
| DB04 司机 | 司机资料、证件、资格审核及历史 |
| DB05 车辆 | 个人车辆资料、证件、司机授权；不做车队管理 |
| DB06 货源 | 发布、审核、可见范围、筛选展示、过期及成交锁定 |
| DB07 报价 | 报价、议价历史、撤回/接受/失效及并发成交 |
| DB08 订单 | 成交结果、双方交易信息快照、状态与取消记录 |
| DB09–DB10 运输 | 只保留成交后的轻量过程信息、关键节点和必要位置点；禁止扩展为 TMS |
| DB11 签收异常 | 签收凭证、结果确认、异常上报和协商过程记录 |
| DB12 消息中心 | 撮合、报价、成交、状态及异常通知 |
| DB13 系统基础设施 | 文件、审计、字典、区域、后台任务、Outbox 等基础支撑 |

## 4. 数据库表数量口径

保留原始 54 张逻辑表历史基线。DB02 的 Organizations、OrganizationMembers 两张表暂缓实施，因此当前实施范围按 52 张表统计。DB09–DB11 中的表保留逻辑复核，但表的存在不代表所有复杂物流能力都纳入 V1.0；尤其 TransportLocationRecords 对应的 GPS 位置数据仅作为可选、低频、经授权的辅助信息。

## 5. 必须修正的旧规格冲突

1. `freight-management` 不得再出现“指定企业”作为 V1.0 可见范围；只支持公开和指定司机。
2. `transport-receipt-exception` 应定义为轻量级过程信息记录，不得表述为完整运输执行、持续定位或调度。
3. `platform-overview` 必须明确平台只做信息撮合及过程信息协同，不承担运输合同、资金流和承运运营。
4. DB05 不得保留企业车辆所有者作为 V1.0 可用分支；不建设车队经营功能。
5. DB13 系统配置不得将企业作用域列入 V1.0 当前实施范围。
6. 不因“撮合平台”定位删除订单、节点、签收和异常的轻量级记录能力；这些能力已属于此前确认的成交后基本闭环。

## 6. 后续字段级复核要求

- 每张表逐字段标记：已恢复、候选、缺失、待确认；不得从业务常识补造历史字段。
- 对 DB09–DB11，逐字段审查其是否服务于轻量级信息协同；持续 GPS、调度、承运运营字段不得仅因表名而默认纳入。
- 若字段只服务于明确排除的运营能力，应标记为 V1.0 不实施/待移出，而不是直接删除历史表或重写 54 表基线。
- 复核所有跨表外键、索引、状态、事务、权限、隐私和保留期限。
- 完成范围核对后，再判断字段字典是否足以生成 DDL；当前仍不满足 DDL 门槛。


## 信息撮合平台范围复核覆盖规则（当前有效）

本节优先于本文较早章节中尚未清理的企业/综合物流设计文字；逐条复核结果见 `matching-platform-audit-round1.md`。

- V1.0 仅按个人用户模式实施。DB02 的 Organizations、OrganizationMembers 暂缓；DB03 只支持平台后台角色授权给个人用户。
- Vehicles 当前仅使用 OwnerUserId；OwnerOrganizationId 及个人/企业所有者二选一约束不属于 V1.0。
- FreightTargets 当前只支持公开或指定司机；不支持企业目标及 OrganizationId。
- DB08–DB11 仅承担成交事实、基本状态、关键节点、签收凭证和异常协商的轻量信息记录，不代表平台承运或建设完整 TMS。
- TransportLocationRecords 为可选能力，默认可暂缓；GPS 不作为发布、报价、成交、签收或订单完成的强制条件。
- 运输节点作为时间事实来源时，Transports 中重复的时间字段只能作为明确维护的查询投影，不能形成第二套独立事实。
- 不纳入车队调度、司机排班、运力池、持续轨迹、电子围栏、运输成本核算、资金托管、司机结算和复杂理赔。
