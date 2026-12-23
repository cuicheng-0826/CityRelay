# DB01–DB13 全库统一审查报告

> 审查对象：城际物流平台 V1.0 数据库逻辑设计 DB01–DB13，以及当前 OpenSpec 文档包。
>
> 审查阶段：逻辑设计审查。本文不代表已生成 SQL Server DDL、EF Core 迁移或完成数据库集成测试。

## 1. 审查结论

DB01–DB13 已形成覆盖 V1.0 核心业务及基础设施的逻辑设计初稿，整体采用单 SQL Server 数据库、模块化单体和 EF Core 的方向合理。当前可以进入数据库结构基线整理，但在生成 DDL 前必须落实本报告列出的约束修订，尤其是：

1. 统一表名、字段类型、状态定义和公共字段规范，消除早期概括文档与详细设计之间的命名冲突。
2. 明确签收记录、取消申请和司机车辆授权的“当前有效记录”约束，避免历史记录与唯一索引相互冲突。
3. 明确运输主表当前司机/车辆与司机/车辆变更历史表之间的唯一数据来源。
4. 明确 Outbox 事件领取租约、失败重试、幂等处理和事件载荷的安全边界。
5. 明确通知幂等键、文件状态流转、审计数据脱敏和保留策略。
6. 为所有逻辑外键、唯一约束、CHECK、过滤唯一索引和关键查询建立统一清单。

## 2. 审查范围与限制

本次审查依据已确认的 DB01–DB13 逻辑设计内容及当前 OpenSpec 文件。DB01–DB13 的完整逐字段原始字典并未全部作为独立文件纳入本 OpenSpec 包，因此本报告可以统一设计规则、关系和已知关键字段，但不能声称已对每个字段逐项完成 SQL 类型级验证。

以下事项仍需在生成 DDL 前根据完整字段字典逐项核对：字段长度、精确可空性、默认值、外键列名、索引 INCLUDE 列、过滤条件、CHECK 表达式，以及 EF Core Fluent API 的实际映射。

## 3. 统一表清单

### DB01–DB03 用户、身份、组织与权限

- Users
- UserIdentities
- UserSessions
- Organizations
- OrganizationMembers
- Roles
- Permissions
- UserRoles
- RolePermissions

### DB04–DB05 司机与车辆

- Drivers
- DriverCertificates
- DriverAuditRecords
- DriverCertificateAuditRecords
- Vehicles
- VehicleCertificates
- VehicleCertificateAuditRecords
- DriverVehicles

### DB06–DB07 货源与报价

- Freights
- FreightTargets
- FreightAttachments
- FreightAuditRecords
- Quotations
- QuotationRecords
- QuotationAttachments

### DB08 订单

- Orders
- OrderSnapshots
- OrderStatusRecords
- OrderCancellationRecords

### DB09–DB10 运输与跟踪

- Transports
- TransportDriverRecords
- TransportVehicleRecords
- TransportNodeRecords
- TransportNodeAttachments
- TransportLocationRecords

### DB11 签收与异常

- ReceiptRecords
- ReceiptAttachments
- TransportExceptions
- TransportExceptionRecords
- TransportExceptionAttachments

### DB12 消息中心

- Notifications
- UserNotifications
- NotificationTemplates
- NotificationDeliveryRecords
- UserNotificationSettings

### DB13 系统管理与基础设施

- SystemConfigurations
- FileRecords
- OperationAuditRecords
- LoginAuditRecords
- DictionaryTypes
- DictionaryItems
- AdministrativeRegions
- BackgroundJobs
- BackgroundJobExecutionRecords
- OutboxMessages

合计 54 张逻辑表。ApiRequestLogs 不计入核心业务表清单，V1.0 默认使用结构化日志系统；只有确有数据库检索或合规留存需求时才另行评审。

## 4. 必须修正项（P0）

### P0-01 统一表名和关系命名

早期设计文档使用过 OrderStatusHistories、TransportRecords、TransportNodes、TrackingLocations、Receipts、AuditLogs 等概括名称，与 DB01–DB13 后续详细设计的规范表名不一致。

**处理：** 以本报告第 3 节表名为唯一逻辑名称；旧名称仅作为历史描述，不得用于新 DDL、实体类或迁移。

### P0-02 统一主键、时间和数值规范

- 业务表主键统一 `BIGINT IDENTITY(1,1)`，业务编号与主键分离。
- 时间统一 UTC，SQL Server 使用 `DATETIME2(3)`；日期-only 字段如确有业务需要才使用 `DATE`。
- 金额使用 `DECIMAL(18,2)`；重量、体积使用 `DECIMAL(18,3)`；经纬度使用 `DECIMAL(10,7)`。
- 并发控制字段使用 SQL Server `ROWVERSION`，EF Core 映射为并发令牌，不把它当作业务时间或可写字段。
- 状态和类型字段使用 `TINYINT`；数量、排序、重试次数按范围使用 `INT` 或 `BIGINT`。
- 文本字段按是否需要 Unicode 选择 `NVARCHAR`；业务编码使用 `VARCHAR`，长度必须有明确上限。

### P0-03 签收记录允许保留历史且只允许一个当前有效版本

原逻辑设计同时要求 `ReceiptRecords.OrderId` 唯一，又设置“已撤销”状态。这会导致一旦撤销签收记录，就无法为同一订单重新提交新的签收记录。

**修订：** ReceiptRecords 支持同一订单多条历史记录，增加 `IsCurrent BIT NOT NULL`。通过过滤唯一索引限制每个订单最多一条 `IsCurrent = 1` 的签收记录。撤销旧记录时在同一事务中将其设为非当前，再创建新记录。历史记录不可物理覆盖。

### P0-04 取消申请的活动记录唯一性

同一订单允许存在多条取消申请历史，但不允许同时存在多条待处理或协商中的活动申请。

**修订：** OrderCancellationRecords 增加 `IsActive BIT NOT NULL`，对 `OrderId` 建立 `WHERE IsActive = 1` 的过滤唯一索引。完成、拒绝或撤回时关闭活动标记。状态与活动标记必须在同一事务中维护，并由 CHECK/应用规则保证组合合法。

### P0-05 运输当前司机/车辆与历史表保持单一事实来源

Transports 主表的当前司机/车辆字段与 TransportDriverRecords、TransportVehicleRecords 都可能表达“当前承运人”，存在双写不一致风险。

**修订：** 保留 Transports.ActualDriverId、ActualVehicleId 作为当前承运关系的快速读取投影；司机/车辆历史表作为变更审计依据。所有新增、替换、终止操作必须通过同一应用服务事务完成，原记录结束、新记录新增、主表当前值更新必须原子提交。历史表分别通过 `IsCurrent` 过滤唯一索引保证每条运输最多一名当前司机和一辆当前车辆。主表当前值与当前历史记录须在集成测试中校验一致。

车辆在运输尚未开始前可暂时为空；进入“运输中”前必须完成车辆确认并校验车辆审核状态、车辆要求和司机车辆授权有效性。运输开始后不得无记录地修改当前司机或车辆。

### P0-06 Outbox 领取必须有可恢复租约

仅有 LockedAt/LockedBy 不足以处理 Worker 崩溃后遗留的处理中事件。

**修订：** 增加 `LockExpiresAt DATETIME2(3)` 或等效租约到期字段。领取事件时以原子条件更新/锁定方式设置处理状态、节点标识和租约到期时间；Worker 崩溃后，租约到期的处理中事件可重新领取。所有状态更新使用并发条件，避免旧 Worker 在租约过期后覆盖新 Worker 的结果。

### P0-07 Outbox 与通知投递必须幂等

- EventId 建立唯一约束。
- 通知生成应按来源事件和通知类型建立幂等约束；建议 Notifications 增加 `SourceEventType` 或确保 `SourceEventId + NotificationType` 能唯一表达一次通知生成。
- 多接收人通过 UserNotifications 表达，不应为每个接收人重复生成相同通知正文。
- 对同一事件允许生成多种通知时，幂等键必须包含通知类型或模板业务键。
- 外部渠道投递以 UserNotificationId + ChannelType 维持投递任务唯一性；重试更新投递记录，不重复创建无界记录。

### P0-08 文件状态与业务引用分离

文件上传、扫描、可用、隔离、待删除和物理删除属于不同生命周期阶段。

**修订：** FileRecords.FileStatus 明确为：0 上传中/待处理、1 可用、2 隔离（扫描不通过或待人工检查）、3 待删除、4 已物理删除、5 上传失败。ScanStatus 单独记录扫描结果。文件在被业务附件引用时不得直接物理删除；物理清理必须先检查有效引用并记录清理结果。文件下载每次重新校验业务权限。

### P0-09 所有历史和审计表禁止级联删除

订单、报价、审核、运输节点、签收、异常、消息投递、操作审计和登录审计等历史记录不得因主对象删除而级联丢失。外键删除行为默认 NO ACTION。普通业务接口不提供历史表物理删除。

## 5. 建议优化项（P1）

### P1-01 外部身份唯一键

UserIdentities 应以提供方、应用/租户命名空间和外部身份标识共同保证唯一。避免依赖可空列组合唯一索引；建议规范化 AppScope 为非空字段。

### P1-02 司机/车辆证件当前版本

DriverCertificates、VehicleCertificates使用 `IsCurrent` 标记当前版本，并分别建立 `(DriverId, CertificateType)`、`(VehicleId, CertificateType)` 的过滤唯一索引。证件审核历史与证件版本分离。

### P1-03 DriverVehicles 授权时间重叠

SQL Server 不具备通用时间区间排斥约束。创建/延长授权时，应用服务必须在事务内校验同一司机与车辆的有效授权区间；使用 SERIALIZABLE 或可证明安全的锁定策略，并配置支持该范围查询的索引，防止并发插入重叠授权。

### P1-04 货源目标与车辆所有者 CHECK

- FreightTargets：仅允许指定司机目标，按 FreightId + DriverId 唯一；不建立企业目标分支。
- Vehicles：OwnerUserId NOT NULL；不设置 OwnerOrganizationId，不建立个人/企业所有者二选一 CHECK。

### P1-05 报价与成交唯一性

- Quotations `(FreightId, DriverId)` 唯一，司机对同一货源议价更新同一主记录，历史写入 QuotationRecords。
- Orders.FreightId 唯一。
- Orders.QuotationId 使用非空过滤唯一索引；固定价直接接单时允许为空。
- 成交使用事务、条件更新和唯一约束共同保护，不以先查后写作为唯一防线。

### P1-06 订单取消和订单完成规则

已完成订单不得取消；运输开始后的取消必须走双方协商流程。订单生命周期状态与运输异常状态分离。部分签收、拒绝签收或阻止完成的未解决异常不能被错误地标记为正常完成。

### P1-07 通知来源事件

Notifications.SourceEventId 不应单独作为全局唯一字段，因为同一业务事件可能触发不同通知类型。采用来源事件 + 通知类型的唯一业务键；UserNotifications `(NotificationId, UserId)` 唯一。

### P1-08 字典项父子关系和默认项

DictionaryItems 的父项必须属于同一个 DictionaryTypeId。可通过复合外键或应用层强校验实现。每个字典类型最多一个启用默认项，建议过滤唯一索引。核心业务状态枚举不得交由后台字典任意修改。

### P1-09 行政区划

AdministrativeRegions.RegionCode 唯一，ParentRegionCode 指向同表 RegionCode。更新行政区划时不得回写历史订单快照。行政区划数据应有明确导入版本和更新记录；如 V1.0 不需要版本历史，可由受控数据导入过程及部署记录管理。

### P1-10 审计数据最小化

OperationAuditRecords 的 BeforeData/AfterData 只记录白名单字段和必要摘要，不保存完整实体快照或敏感明文。登录审计 LoginAccount 不应长期保存未经保护的手机号、邮箱等完整账号；优先保存脱敏展示值及可检索的 HMAC/规范化摘要，密钥由应用安全配置管理。

### P1-11 系统配置安全

SystemConfigurations 的 `(ConfigKey, ScopeType, ScopeId)` 唯一；平台级 ScopeId 固定为 0。IsEncrypted 配置必须通过密钥管理能力加解密，不能将加密密钥与密文保存在同一配置表。配置变更要有审计记录和缓存失效机制。

### P1-12 文件哈希不作为全局唯一

FileHash 可用于完整性检查和重复文件提示，但不建议全局唯一：不同用户/业务可能合法上传相同文件，且全局去重可能泄露文件是否已存在。存储键应唯一；访问授权始终按业务关联判断。

### P1-13 GPS 数据

TransportLocationRecords 按 `(TransportId, GpsOccurredAt)` 建立主查询索引；可增加 `(DriverId, GpsOccurredAt)` 供审计查询。明确采样频率、定位精度过滤、补传规则、数据访问范围和保留期限。仅在运输期间、司机授权范围内采集，运输结束后停止。

### P1-14 后台任务

BackgroundJobs 仅存任务定义和调度配置；BackgroundJobExecutionRecords 每次实际执行单独记录。定时任务多实例调度需有分布式锁/数据库原子领取机制。任务处理器名称必须映射到代码注册的白名单处理器，禁止数据库参数直接执行任意代码。

## 6. 暂不纳入 V1.0（P2）

- 独立 API 请求日志数据库表：默认使用结构化日志系统。
- 独立 Inbox/消费者收件箱表：V1.0 模块化单体同库场景先通过业务唯一约束和事务内幂等实现；出现跨进程消费者或外部消息代理时再单独设计。
- GPS 分区表、独立轨迹数据库或时序数据库：当前规模先使用 SQL Server 普通表和合适索引，按实际数据量评估。
- 完整文件版本管理、内容分发网络和跨区域对象存储：不作为 V1.0 数据库基线要求。
- 通用工作流引擎、复杂任务编排和分布式调度平台：V1.0 使用受控后台 Worker。

## 7. 统一关系与约束检查清单

| 领域 | 必须落实的约束 |
|---|---|
| 身份 | Users 登录标识唯一；UserIdentities 提供方+AppScope+外部标识唯一；UserSessions 凭据哈希唯一或满足轮换规则 |
| 权限 | DB02 暂缓；UserRoles/RolePermissions 关联唯一；平台角色仅授权个人用户 |
| 司机车辆 | Drivers.UserId 唯一；证件当前版本过滤唯一；Vehicles 个人/企业所有者二选一；DriverVehicles 当前授权唯一且有效期无重叠 |
| 货源 | FreightNo 唯一；FreightTargets 目标对象二选一且不重复；附件关联不重复；审核历史只追加 |
| 报价 | QuotationNo 唯一；(FreightId, DriverId) 唯一；报价历史只追加 |
| 订单 | OrderNo、FreightId 唯一；QuotationId 非空时唯一；OrderSnapshots.OrderId 唯一；取消活动申请每单最多一条 |
| 运输 | TransportNo、Transports.OrderId 唯一；每条运输最多一名当前司机和一辆当前车辆；节点编号唯一；定位坐标范围合法 |
| 签收异常 | 每单最多一条当前签收记录；异常编号唯一；异常处理记录只追加；附件复合关系有效 |
| 通知 | NotificationNo 唯一；来源事件幂等键唯一；UserNotifications(NotificationId,UserId) 唯一；模板编码+版本唯一；用户设置唯一 |
| 文件审计 | FileNo、存储定位唯一；审计编号唯一；审计记录只追加；文件物理删除前检查引用 |
| 基础设施 | DictionaryCode 唯一；字典项类型+编码唯一；JobCode/ExecutionNo/EventId 唯一；Outbox 领取与租约具备并发保护 |

## 8. 索引设计原则

1. 所有唯一约束优先以唯一索引实现，并明确 NULL 语义和过滤条件。
2. 高频列表查询索引遵循等值过滤列在前、排序列在后；结合实际查询 SQL 决定 INCLUDE 列。
3. 不为每个外键机械创建重复索引；检查 SQL Server 外键检查、关联查询和删除更新路径。
4. 大型历史表按时间与业务主键建立组合索引，分页使用稳定排序键。
5. GPS、通知投递、审计和任务执行等增长型表需制定数据保留和归档策略。
6. 生成 DDL 前对每个索引记录用途、对应查询和预期排序，避免重复/低选择性索引。

## 9. 生成 SQL 前的阻断条件

以下事项未完成前，不应宣布数据库结构定稿：

- DB01–DB13 完整字段字典逐列统一类型、长度、可空、默认值。
- 所有外键和删除行为清单完成。
- 所有状态枚举、CHECK 和过滤唯一索引条件完成。
- ReceiptRecords、OrderCancellationRecords、运输当前司机/车辆关系按本报告修订。
- Outbox 租约和通知幂等方案落实。
- 敏感字段加密、脱敏和日志排除规则落实。
- SQL Server 目标版本确认，EF Core 映射和迁移策略确认。
- 对成交、取消、授权、签收、Outbox 并发领取编写集成测试方案。

## 10. 验证状态

- 已检查当前 OpenSpec ZIP 的文件结构和文档内容。
- 已完成基于现有逻辑设计摘要的跨模块一致性审查和设计修订建议。
- 尚未生成 SQL Server DDL。
- 尚未运行 OpenSpec CLI 校验。
- 尚未运行 EF Core Migration、SQL Server 部署或数据库集成测试。


## 8. DB09–DB13 补充审查结论

### P0 补充约束

1. **运输当前承运人一致性：** `Transports.ActualDriverId/ActualVehicleId` 为当前投影；`TransportDriverRecords`、`TransportVehicleRecords` 的当前行通过 `IsCurrent` 过滤唯一索引约束。主表更新、旧行结束和新行插入必须同事务。
2. **运输开始前车辆完整性：** 车辆可在运输准备阶段暂空，但运输进入实际运输状态前必须完成车辆确认，并校验车辆审核状态、货物车辆要求和司机车辆授权有效期。
3. **签收版本：** `ReceiptRecords` 不再对 OrderId 建无条件唯一索引；使用 `IsCurrent` 过滤唯一索引，支持撤销后重提并保留历史。
4. **异常附件归属：** `TransportExceptionAttachments.ExceptionRecordId` 若非空，必须确保对应处理记录属于同一 ExceptionId。SQL Server NULL 唯一语义需通过分过滤索引或显式附件范围字段解决。
5. **通知幂等：** 通知主记录按来源事件类型、来源事件 ID、通知类型建立幂等范围；接收用户列表放在 UserNotifications，不把 UserId 纳入通知主记录唯一键。
6. **投递任务幂等：** 同一 UserNotificationId + ChannelType 对应一个可重试投递任务，重试更新状态/计数，不无界创建重复投递记录。
7. **文件下载授权：** 文件可用状态与扫描通过状态必须同时满足；下载时重新校验业务对象权限。解绑业务关联不代表文件可以物理删除。
8. **Outbox 租约：** 增加 LockExpiresAt，领取采用原子条件更新，租约过期可恢复；旧 Worker 结果更新须验证租约所有权/并发令牌。

### P1 建议

- GPS 原始记录以 `(TransportId, GpsOccurredAt)` 为主查询索引；高频定位只在必要时更新 Transports 的最后有效位置投影。保留期限上线前根据隐私法规和业务必要性确定。
- 行政区划导入需保存 DataVersion，避免源数据升级覆盖订单快照。
- BackgroundJobs.HandlerName 只映射代码白名单，JobParameters 进行 schema 校验。
- 审计 JSON 只记录必要字段差异并脱敏，避免保存完整敏感对象。
- 通知模板升级不改变已发布通知的渲染正文。

### V1.0 不纳入

独立 GPS 时序数据库、独立消息代理、通用工作流引擎、强制 API 请求日志数据库表均不纳入当前核心表结构。

### 审查限制

DB09–DB13 字段字典已补充到逻辑工作稿，但 DB01–DB08 仍需逐列复核，全部 54 张表尚未达到正式 DDL 生成门槛。本轮未执行 SQL Server DDL、EF Core 迁移或数据库集成测试；OpenSpec CLI 验证状态也需在可用项目环境中实际执行后更新。


## 10. 第一轮逐字段审查补充结论

详见同目录 `field-audit-round1.md`。本轮对 DB09–DB13 的字段工作稿进行了文档级审查，记录了运输司机/车辆当前记录组合约束、节点附件计数冗余、GPS 授权证据、签收跨表一致性、异常附件 NULL 唯一索引、通知幂等键范围、文件存储键组合唯一性、配置加密密钥版本、字典父子复合外键及 Outbox 租约等问题。

**DDL 门槛仍不通过。** DB01–DB08 完整字段字典缺失或不完整；本轮不推测补造。恢复原始字段资料并完成差异修订后，方可重新评估。


## 11. DB01–DB13 全库第二轮统一复核（本轮）

详见同目录 `field-audit-round2.md`。第二轮完成了 54 张表文档基线的跨模块一致性复核，发现 DB13 九表对话方案与 OpenSpec 十表/54 表基线不一致、系统配置作用域定义存在两套方案、文件存储键/哈希/状态定义存在差异，以及 Outbox 旧 Worker 防覆盖需 fencing token 等问题。当前暂保留 OpenSpec 54 表基线，不擅自新增 FileReferences 或删除 AdministrativeRegions、BackgroundJobExecutionRecords。

**结论仍为 DDL 不通过。** DB01–DB03 缺完整字段表，DB04–DB08 字段资料不完整，DB09–DB13 仍有字段级差异；本轮未执行 SQL Server、EF Core 或 OpenSpec CLI 验证。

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


## V1.0 撮合平台范围清理（权威覆盖）

本节优先于本文较早的综合平台历史描述：
- DB02 Organizations、OrganizationMembers 暂缓，不实施、不建立运行时依赖。
- DB03 只保留平台后台 RBAC；UserRoles 不含 OrganizationId/组织作用域。
- DB05 Vehicles 只保留个人所有者 OwnerUserId；不含 OwnerOrganizationId。
- DB06 FreightTargets 只支持公开或指定司机；不含企业目标、OrganizationId。
- DB12 Notifications 不包含企业收件对象、企业发送者类型或企业关联字段。
- DB13 SystemConfigurations 仅全局/用户作用域；FileRecords 不含 UploadOrganizationId；OperationAuditRecords 不含 OrganizationId。
- 订单、运输、签收、异常仅为成交后轻量信息记录，不表示平台承运或完整 TMS。
