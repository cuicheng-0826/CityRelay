# DB01–DB13 全库逐字段审查记录（第一轮）

> 审查状态：**部分完成，尚未达到 DDL 定稿门槛**。本记录区分已有字段证据与待恢复资料，不以推测填补缺失字段。
>
> 审查依据：当前 OpenSpec 字段字典、全库审查报告、已确认业务规则摘要及本轮可读取的历史设计内容。DB01–DB03 完整字段字典未在当前文档包中；DB04–DB08 仅有部分字段概要，因此不能声称 54 张表已经逐字段全部核实。

## 1. 覆盖情况

| 模块 | 表数 | 本轮审查结论 | 主要限制 |
|---|---:|---|---|
| DB01–DB03 用户/组织/权限 | 9 | 暂缓逐字段核实 | 缺完整逐字段原始字典；仅能核实已确认唯一键、安全规则 |
| DB04–DB05 司机/车辆 | 8 | 部分核实 | 有关键字段与约束摘要，需恢复全部字段定义 |
| DB06 货源 | 4 | 部分核实 | 有字段概要和业务约束，需核对完整长度、NULL、默认值 |
| DB07 报价 | 3 | 部分核实 | 有字段概要；需核实所有报价内容变更是否均有快照/历史覆盖 |
| DB08 订单 | 4 | 部分核实 | 有字段概要；订单状态恢复、快照字段和可空性仍需核验 |
| DB09–DB10 运输/跟踪 | 6 | 已完成文档级字段审查，仍需业务模型复核 | GPS 同意证据、节点修订语义、冗余计数等需明确 |
| DB11 签收/异常 | 5 | 已完成文档级字段审查，仍需业务模型复核 | 签收数量口径、异常结果枚举、异常与订单阻断规则需细化 |
| DB12 消息中心 | 5 | 已完成文档级字段审查，仍需业务模型复核 | 通知幂等键范围、投递尝试粒度需明确 |
| DB13 系统/基础设施 | 10 | 已完成文档级字段审查，仍需业务模型复核 | 加密密钥版本、文件哈希语义、后台任务租约需明确 |

## 2. 全库必须统一的字段规范

1. 所有业务编号应统一字符集、长度和排序规则；若编号只含 ASCII，优先 `VARCHAR(32)`，不得在不同表无理由混用 `NVARCHAR(32)` 与 `VARCHAR(32)`。
2. 所有时间均保存 UTC `DATETIME2(3)`；业务时间、平台接收时间分别命名，不以单一 `CreatedAt` 替代发生时间。
3. 金额统一 `DECIMAL(18,2)`，重量/体积统一 `DECIMAL(18,3)`，经纬度 `DECIMAL(10,7)`。
4. 所有可更新主表才使用 `UpdatedAt`、`UpdatedBy`、`ROWVERSION`；只追加历史表不得为了模板统一而增加可更新字段。
5. `ROWVERSION` 是数据库生成的并发令牌，不是时间戳，禁止应用赋值。
6. 外键默认 `ON DELETE NO ACTION`；核心交易、历史、审计、文件引用不得级联删除。
7. 所有状态字段必须有固定枚举定义、合法迁移矩阵及数据库 CHECK；不可由可编辑字典任意改变状态值语义。
8. 加密字段应有密钥版本/算法版本的可恢复设计；密文不能直接用于查重，需另设受控 HMAC 摘要字段。

## 3. DB09–DB10 逐表审查意见

### 3.1 Transports

- `OrderId` 唯一约束正确，落实一个订单最多一条运输记录。
- `ActualDriverId NOT NULL` 与“创建运输时司机已确定”的流程一致；若未来允许先建运输再指派司机，必须改为可空并同步调整状态门槛，V1.0 当前建议保持必填。
- `ActualVehicleId` 可空只允许发生在运输开始前；状态进入运输中前必须非空，且通过车辆审核、车型要求、司机授权有效期校验。
- `CompletedAt >= StartedAt` 的 CHECK 不能覆盖任一时间为空的语义；建议增加成对一致性规则：运输完成状态必须有 StartedAt/CompletedAt，未完成状态不应提前写 CompletedAt。
- 主表当前司机/车辆是投影，历史表为变更依据；三处必须同事务维护，禁止独立仓储分别提交。

### 3.2 TransportDriverRecords / TransportVehicleRecords

- `IsCurrent` 过滤唯一索引保证每条运输最多一个当前司机/车辆，设计合理。
- 增加 CHECK 组合规则：`IsCurrent=1` 时 `EndedAt IS NULL`；`IsCurrent=0` 时 `EndedAt IS NOT NULL`；`EndedAt >= EffectiveAt`。
- `ChangeType=3 解除` 后不应仍有当前关系；解除操作需将主表投影置空，但运输开始后是否允许解除必须由状态机限制。
- 当前司机/车辆记录必须与 Transports.ActualDriverId/ActualVehicleId 对应；普通 CHECK 无法跨表实现，必须由同一事务服务和集成测试保证。
- 建议增加 `(TransportId, EffectiveAt)` 索引，便于按运输查看完整变更历史。

### 3.3 TransportNodeRecords

- `NodeNo` 唯一、坐标成对出现、节点类型/状态 CHECK 合理。
- `AttachmentCount` 属于冗余投影；推荐删除该字段并通过附件表计数，避免节点附件增删失败导致计数漂移。若保留，附件关联与计数更新必须同事务完成，并安排一致性校验。
- `SupersedesNodeId` 应禁止指向自身；还需校验被替代节点属于同一 TransportId，并防止循环替代链。
- 更正/作废必须保留原节点内容。推荐更正时新增节点并设置 `SupersedesNodeId`；旧记录可标记已更正，但需审计原状态，不得无痕覆盖节点内容。

### 3.4 TransportNodeAttachments

- `(TransportNodeRecordId, FileId)` 唯一正确；附件类型和排序 CHECK 合理。
- 需要校验节点状态已作废时是否允许新增附件；建议禁止向已作废节点继续添加附件。
- FileRecords 的扫描状态和访问权限必须在下载时再次验证。

### 3.5 TransportLocationRecords

- 坐标、精度、速度、方向范围需用 CHECK；速度单位 km/h 必须在 API 和客户端协议统一。
- `GpsOccurredAt` 与 `ReceivedAt` 必须分开保留；补传不能将采集时间改写为接收时间。
- `ConsentVersion` 单字段不足以独立证明授权事实。上线前必须有可审计的司机定位授权记录（授权文本版本、授权时间、撤回时间/状态、用户身份）；若复用现有审计或用户授权模型，需在规格中明确引用关系，不能仅凭每条 GPS 行上的版本字符串推断已授权。
- `DeviceIdentifier` 应存不可逆摘要或经批准的最小化标识，禁止收集无业务必要的设备硬件标识。
- 需要唯一/去重策略。建议由服务端基于 TransportId、DriverId、GpsOccurredAt 和坐标摘要执行幂等去重；不建议简单唯一 `(TransportId,GpsOccurredAt)`，因为同一时刻可能有合法多源数据。
- GPS 保留期限不得凭空设定，部署前形成隐私影响评估与数据保留策略。

## 4. DB11 签收与异常审查意见

### 4.1 ReceiptRecords

- `IsCurrent` + `WHERE IsCurrent=1` 过滤唯一索引解决撤销后重新提交问题，正确。
- 同时对 `OrderId` 和 `TransportId` 建立当前记录过滤唯一索引可防止跨运输错配；因一个订单仅一条运输记录，两者应在业务层保持一致。
- 必须增加复合关系校验，确保 ReceiptRecords.OrderId 与 TransportId 所属订单一致。可通过 Transports 增加候选键 `(Id,OrderId)` 并使用复合外键，或在事务服务强制校验并集成测试。
- `ReceiptResult` 与 `ReceiptStatus` 是不同维度，不能混用；正常签收、部分签收、拒绝签收必须分别决定后续确认/异常流程。
- 件数之间不能简单要求 `ActualReceivedCount + DamagedCount + MissingCount + RejectedCount = ExpectedPackageCount`，除非业务先明确各分类互斥且统计口径一致。当前建议只校验非负，并将统计口径写入业务规格。
- 正常签收完成订单必须要求当前签收记录有效、结果为正常、状态已确认；部分/拒收/争议或阻断异常不得直接完成。
- `ReceiverNameEncrypted`、`ReceiverPhoneEncrypted` 应配套密钥版本或统一加密封装格式。

### 4.2 ReceiptAttachments

- `(ReceiptId,FileId)` 唯一合理；文件实体不因解除关联而物理删除。
- 已撤销签收附件仍应保留可审计引用；普通用户是否可见由签收记录状态和业务权限决定。

### 4.3 TransportExceptions

- 异常状态独立于订单/运输状态，设计正确。
- `HandlingResult TINYINT` 若使用字典，应区分可配置的处理结果分类与不可配置的 ExceptionStatus 状态枚举。
- `IsOrderBlocked` 不能由任意上报人自由设置；应由受控业务规则或授权处理人设置，并记录原因及历史。
- 需要校验 `ReceiptId` 若非空，必须属于相同 OrderId/TransportId；建议复合外键或事务服务校验。
- `ResolvedAt` 仅在已解决/已关闭等允许状态出现；状态与时间字段组合需在应用层和 CHECK 中约束。
- 异常处理结果不构成法律责任认定，描述中不得暗示平台已完成责任裁定。

### 4.4 TransportExceptionRecords / Attachments

- 历史记录只追加；ActionType、PreviousStatus、CurrentStatus 应与主表更新同事务。
- `ExceptionRecordId` 可空时，普通 `(ExceptionRecordId,FileId)` 唯一索引会受 SQL Server NULL 唯一语义影响；应使用分过滤唯一索引：一类约束记录级附件，一类约束异常级附件，或引入明确 AttachmentScope。
- 应通过复合外键/应用事务保证 ExceptionRecordId 对应的异常 ID 与附件表 ExceptionId 一致。

## 5. DB12 消息中心审查意见

### 5.1 Notifications / UserNotifications

- 通知主记录与每用户收件关联分离，结构合理。
- `SourceEventId` 不能单独全局唯一，否则同一业务事件向货主、司机、企业成员等多个用户通知时会被错误阻断。
- 推荐幂等唯一键为 `(SourceEventId, NotificationType, NotificationCategory)` 或明确的 `(SourceEventId, NotificationType, RecipientScopeKey)`；同一通知面向多个用户时，通过 UserNotifications 生成多条收件关联。
- `UserNotifications(NotificationId,UserId)` 唯一合理；已读不因重复投递重置。
- `IsDeleted` 仅表示用户侧隐藏/删除，不应删除 Notifications 主记录或其他用户收件关联。
- 业务跳转必须重新校验用户当前业务数据权限，不得以通知存在作为授权。

### 5.2 NotificationDeliveryRecords

- 当前字段形态更像“每个用户、渠道一条投递状态聚合记录”，`AttemptCount` 表示重试次数；应在设计说明明确粒度。
- 若要求每次尝试可审计，应另设 DeliveryAttemptNo/AttemptedAt 的独立流水，或明确本表每次尝试新增一行并移除聚合式覆盖。V1.0 推荐一条投递任务记录 + 独立尝试历史，若不新增表则至少将错误历史放入受控结构化日志/审计。
- 需要唯一键防止同一 UserNotificationId + ChannelType 重复创建活动投递任务。
- 外部短信/邮件/微信渠道仅预留，不应在 V1.0 默认启用。

### 5.3 Templates / Settings

- `(TemplateCode,TemplateVersion)` 唯一合理；渲染后正文应固化，模板后续修改不回写历史通知。
- 用户偏好不得关闭账户安全、重要交易及法律/平台必要通知；服务端强制分类规则优先于设置表。

## 6. DB13 系统管理审查意见

### 6.1 SystemConfigurations

- `(ConfigKey,ScopeType,ScopeId)` 唯一需明确 NULL 语义。推荐 ScopeId 规范化为 NOT NULL（全局范围使用约定值），或使用计算列/过滤唯一索引，避免 SQL Server 唯一索引对 NULL 的非预期行为。
- `IsEncrypted=1` 时 ConfigValue 必须为加密封装值，且必须具备密钥版本；不得将密钥本身存放在同一配置库。
- 配置变更需版本递增并审计；高风险配置变更需权限与审批策略。

### 6.2 FileRecords

- `FileHash` 作为普通索引可用于重复文件检测，但不能默认全局唯一；同一内容可能合法被不同用户/业务重复上传。
- `StorageKey` 唯一合理；需明确 StorageProvider + StorageContainer + StorageKey 的组合唯一语义。若 StorageKey 只在容器内唯一，应改为三列复合唯一。
- 建议增加 `EncryptionKeyVersion`（加密文件时必填）以及 `ScanCompletedAt`/扫描结果元信息（如需安全审计）。
- `FileStatus=已删除` 不应意味着立即物理删除；必须等待引用检查、保留期限和后台清理确认。
- 文件名、ContentType、扩展名均为不可信输入，下载时使用安全响应头并避免路径穿越。

### 6.3 OperationAuditRecords / LoginAuditRecords

- 审计数据只追加，BeforeData/AfterData 必须白名单字段和脱敏，禁止密码、验证码、Token、身份证/电话明文及密文全量复制。
- `LoginAccount` 应按安全策略脱敏或保存不可逆摘要；失败原因不得包含用户提交的密码/验证码。
- IP、UserAgent、DeviceIdentifier 属于可识别/跟踪信息，应制定访问权限和保留期限。

### 6.4 DictionaryTypes / DictionaryItems / AdministrativeRegions

- DictionaryItems 的父子项必须属于同一 DictionaryTypeId；推荐复合候选键 `(Id,DictionaryTypeId)` + 复合外键 `(ParentItemId,DictionaryTypeId)`。
- 必须阻止 ParentItemId=Id 和循环引用；循环检测在服务层/导入校验执行。
- 被业务引用的字典项、行政区划编码不能物理删除，应停用并保留历史快照。
- AdministrativeRegions.RegionLevel 的层级定义需与实际数据源一致，不能把“省市区”固定假设扩展到所有特殊行政区划而不验证。

### 6.5 BackgroundJobs / BackgroundJobExecutionRecords

- HandlerName 必须映射代码白名单，参数 JSON 必须做 schema 校验，不可任意反射执行。
- 需要明确同一 JobCode 的并发执行锁、租约过期恢复和手动触发权限；ExecutionMode 不能只靠字段值实现分布式互斥。
- DurationMilliseconds 应由服务端计算；CompletedAt 不早于 StartedAt；运行中状态对应 CompletedAt 为空。
- 失败信息和 ResultSummary 必须脱敏，避免写入凭据或完整业务敏感数据。

### 6.6 OutboxMessages

- `EventId` 全局唯一合理；消费端必须按 EventId 幂等。
- `LockExpiresAt` 是崩溃恢复的必要字段；领取必须采用原子 UPDATE/OUTPUT 或等效锁定，不能先 SELECT 再无锁 UPDATE。
- 旧 Worker 租约过期后不得覆盖新 Worker 结果，更新时必须校验 LockedBy、LockExpiresAt 和当前状态。
- EventPayload 必须版本化、最小化并排除明文敏感信息；达到最大重试次数后进入死信/终止状态并告警。

## 7. DB01–DB08 仍缺少逐字段核实材料

以下项目不得以本报告推断为已定稿：

- DB01–DB03：Users、UserIdentities、UserSessions、Organizations、OrganizationMembers、Roles、Permissions、UserRoles、RolePermissions 的完整字段行、长度、NULL、默认值、索引及外键。
- DB04–DB05：8 张司机/车辆表的完整字段行，特别是证件版本、审核历史、车辆所有者 CHECK、授权时间区间约束。
- DB06：4 张货源表的完整字段行，特别是地址/联系人加密封装、货源可见范围与目标记录一致性、价格模式字段组合。
- DB07：3 张报价表的完整字段行，特别是报价有效期、撤回后重新报价、修改报价内容的历史快照覆盖。
- DB08：4 张订单表的完整字段行，特别是 QuotationId 是否允许 NULL、订单快照报价字段、取消恢复状态和取消申请最终同意条件。

处理要求：从用户已有历史设计文件或原始设计记录恢复字段字典；无法恢复的字段标记“待业务确认”，不得自行补齐成最终字段。

## 8. 当前 DDL 门槛结论

**结论：不通过，暂不生成正式 DDL。** 原因不是整体架构不可行，而是 DB01–DB08 的逐字段原始资料不完整，且 DB09–DB13 尚有上述字段/约束细节需落实。允许开展下一步的工作是恢复历史字典、形成字段差异表和约束清单；不得把本审查记录等同于数据库结构已最终定稿。
