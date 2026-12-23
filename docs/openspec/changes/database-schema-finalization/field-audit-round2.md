# DB01–DB13 全库第二轮统一复核报告

> 复核状态：**第二轮跨模块一致性复核已完成；完整逐字段定稿未完成；正式 SQL Server DDL 门槛仍不通过。**
>
> 复核依据：当前 OpenSpec 第一轮文档包、字段字典工作稿、第一轮审查报告，以及截至本轮的已确认业务规则。对没有原始字段证据的内容，只记录差异和待办，不推测补齐。

## 1. 复核范围与结论口径

本轮覆盖 DB01–DB13 的 54 张逻辑表，复核维度包括：表清单、命名、字段类型基线、NULL/默认值语义、主外键、唯一/过滤索引、状态维度、历史留存、事务边界、并发控制、敏感数据和文件/消息生命周期。

本轮“全库第二轮复核完成”指：**对现有文档和已确认规则完成跨模块一致性检查，并形成差异与修订清单**；不表示 54 张表已逐字段从原始资料核实。DB01–DB03 缺少完整字段字典，DB04–DB08 仍只有部分字段资料，DB09–DB13 也有字段/类型冲突待解决。

状态标记：

- **已确认**：用户已确认或现有 OpenSpec 多处一致记录的业务规则。
- **文档基线**：现有第一轮 OpenSpec 中已有明确字段/约束，但尚未经过目标 SQL Server 验证。
- **建议修订**：本轮发现的风险及推荐方案，进入最终字段字典前应落实。
- **待确认/待恢复**：证据不足，不能作为定稿事实。

## 2. 表清单与命名一致性（P0）

### 2.1 当前 OpenSpec 的 54 张表基线

| 模块 | 表数 | 当前文档基线 |
|---|---:|---|
| DB01 用户认证 | 3 | Users、UserIdentities、UserSessions |
| DB02 企业组织 | 2 | Organizations、OrganizationMembers |
| DB03 角色权限 | 4 | Roles、Permissions、UserRoles、RolePermissions |
| DB04 司机 | 4 | Drivers、DriverCertificates、DriverAuditRecords、DriverCertificateAuditRecords |
| DB05 车辆 | 4 | Vehicles、VehicleCertificates、VehicleCertificateAuditRecords、DriverVehicles |
| DB06 货源 | 4 | Freights、FreightTargets、FreightAttachments、FreightAuditRecords |
| DB07 报价 | 3 | Quotations、QuotationRecords、QuotationAttachments |
| DB08 订单 | 4 | Orders、OrderSnapshots、OrderStatusRecords、OrderCancellationRecords |
| DB09–DB10 运输与跟踪 | 6 | Transports、TransportDriverRecords、TransportVehicleRecords、TransportNodeRecords、TransportNodeAttachments、TransportLocationRecords |
| DB11 签收与异常 | 5 | ReceiptRecords、ReceiptAttachments、TransportExceptions、TransportExceptionRecords、TransportExceptionAttachments |
| DB12 消息中心 | 5 | Notifications、UserNotifications、NotificationTemplates、NotificationDeliveryRecords、UserNotificationSettings |
| DB13 系统管理与基础设施 | 10 | SystemConfigurations、FileRecords、OperationAuditRecords、LoginAuditRecords、DictionaryTypes、DictionaryItems、AdministrativeRegions、BackgroundJobs、BackgroundJobExecutionRecords、OutboxMessages |
| **合计** | **54** | 当前 OpenSpec 文档基线 |

### 2.2 与近期对话中 DB13 九表描述的差异

近期对话曾使用另一套 DB13 九表名称：`SystemConfigurations`、`FileRecords`、`FileReferences`、`OperationLogs`、`AuditLogs`、`Dictionaries`、`DictionaryItems`、`BackgroundJobs`、`OutboxMessages`。该清单与当前 54 表文档基线不一致：

- 新增了 `FileReferences`；
- 将 `OperationAuditRecords`、`LoginAuditRecords` 分别改称 `OperationLogs`、`AuditLogs`；
- 将 `DictionaryTypes` 改称 `Dictionaries`；
- 未列出 `AdministrativeRegions` 和 `BackgroundJobExecutionRecords`。

若按该九表清单替换 DB13，表总数将由 54 变为 53（新增 1 张、移除 2 张，另有 3 处命名变化）。目前没有足够的用户确认依据证明这些结构变化已经正式批准。

**本轮处理决定：** 保留当前 OpenSpec 中的 54 张表及 DB13 十表作为文档基线；九表方案仅记录为待统一差异，不将 `FileReferences` 加入正式清单，不删除行政区划和后台任务执行历史表，也不静默重命名审计/字典表。后续如决定调整，必须单独形成明确的表迁移/替换决策，并同步更新总表数、关系图、字段字典、能力规格和迁移任务。

## 3. 全库统一字段类型与命名复核

| 项目 | 统一规则/复核意见 | 状态 |
|---|---|---|
| 主键 | `BIGINT IDENTITY(1,1)`；外键 `BIGINT` | 文档基线 |
| 业务编号 | 默认 `VARCHAR(32)`；更长编码须逐字段说明理由 | 建议统一 |
| 中文文本 | `NVARCHAR(n)`；仅确有长正文/JSON 使用 `NVARCHAR(MAX)` | 文档基线 |
| 金额 | `DECIMAL(18,2)`，币种独立 `CHAR(3)` | 已确认技术基线 |
| 重量/体积 | `DECIMAL(18,3)`，单位需在业务定义明确 | 已确认技术基线 |
| 经纬度 | `DECIMAL(10,7)`，并有范围 CHECK | 已确认技术基线 |
| 时间 | `DATETIME2(3)`，统一 UTC；业务发生时间与接收时间分开 | 已确认技术基线 |
| IP | `VARCHAR(45)` | 文档基线 |
| 状态/类型 | `TINYINT` 固定枚举；核心状态不得由普通可编辑字典改变语义 | 已确认原则 |
| 布尔 | `BIT NOT NULL`，默认值逐列明确 | 待逐列落实 |
| 并发令牌 | 可更新主表使用 `ROWVERSION`；历史追加表通常不使用 | 已确认原则 |
| 外键删除 | 默认 `ON DELETE NO ACTION`；交易、历史、审计、文件引用不级联删除 | 已确认原则 |
| 加密字段 | 统一密文封装、算法/密钥版本；全局规范倾向 `VARBINARY`，与既有 `NVARCHAR` 候选字段需逐项协调 | 待字段级定稿 |

### 3.1 已发现的字段类型冲突

1. `FileRecords.StorageProvider` 在对话摘要中出现过 `TINYINT`，现有字段字典为 `VARCHAR(32)`；本轮保留字段字典为文档基线，必须在最终字段字典中只保留一种类型。
2. `FileRecords.StorageContainer`、`StorageKey` 在不同摘要中出现 `VARCHAR`/`NVARCHAR` 差异；现有详细字段字典为 `NVARCHAR(128)`、`NVARCHAR(512)`，需结合存储供应商键字符集确认。
3. 文件密文、身份证密文、手机号/地址密文在历史摘要中出现 `NVARCHAR` 与全局 `VARBINARY` 两种方案；不得混用未定义编码的密文字符串。需统一加密封装格式、密钥版本和序列化方式。
4. 业务编号在不同表出现 32、50、64 长度。默认采用 `VARCHAR(32)`，确需更长时应在字段字典登记例外，不得机械截断已有业务编码。
5. `FileHash` 在不同摘要中出现可空/非空差异。若文件记录在上传完成、哈希计算前创建，则需允许暂空并在转为可用前要求有值；若先算哈希再建记录，则可 NOT NULL。须与上传流程一并定稿。

## 4. DB01–DB03：用户、组织和权限复核

**证据状态：** 9 张表缺完整原始逐字段字典，本轮只能复核已确认的业务不变量。

- `UserIdentities` 唯一范围必须是 `ProviderCode + ProviderAppScope + IdentityValue`；`ProviderAppScope` 应规范化为非空值，避免 NULL 唯一语义不清。
- `OrganizationMembers(OrganizationId, UserId)` 唯一；企业角色授权必须校验成员有效状态和组织范围。
- `Roles.RoleCode`、`Permissions.PermissionCode` 唯一；`RolePermissions(RoleId, PermissionId)` 唯一。
- `UserRoles` 的平台级/组织级作用域唯一性必须拆分过滤索引或使用规范化作用域键；仅写“组合唯一”不足以定义 SQL Server 的 NULL 语义。
- Refresh Token 只保存哈希/摘要；会话撤销、过期、轮换规则需要在完整字段字典中恢复。
- 登录标识唯一规则、密码凭据字段、用户状态与认证状态分离、组织信用代码唯一策略仍需逐列核验。

**结论：** 不得声称 DB01–DB03 字段定稿；恢复原始字段表前不生成对应 DDL。

## 5. DB04–DB05：司机和车辆复核

**证据状态：** 8 张表有字段和约束摘要，但完整字段类型、长度、NULL、默认值仍需恢复。

- `Drivers.UserId` 唯一；一个用户最多一份司机档案。
- 身份证使用加密密文；另存 HMAC 摘要用于重复校验；展示只允许后四位。密文类型、加密封装、密钥版本必须统一。
- `DriverStatus` 与 `AuditStatus` 分开；司机证件、车辆证件的当前版本使用 `IsCurrent` 过滤唯一索引。
- `Vehicles.OwnerUserId` 与 `OwnerOrganizationId` 必须恰好一个非空；VehicleNo 和标准化车牌分别唯一。
- `DriverVehicles` 保留授权历史；有效期不得重叠。应用层必须在事务中使用 SERIALIZABLE 或等效锁定策略，防止并发插入重叠授权。
- 证件当前版本、审核状态与证件有效期的承运资格校验必须在运输开始/更换司机车辆时再次执行。

**待恢复：** 司机身份证密文字段命名/类型历史出现 `IdentityNoEncrypted VARBINARY(512)` 与 `IdCardEncrypted NVARCHAR(500)` 两版；不得在未核对加密封装前直接选定。

## 6. DB06–DB08：货源、报价和订单复核

**证据状态：** 11 张表只有部分字段资料，完整字段字典仍需恢复。

### 6.1 货源

- `Freights.FreightNo` 唯一；价格模式 1 固定价格、2 自由报价、3 固定价格加议价。
- 固定价格及固定价格加议价要求预期金额大于 0；自由报价的预期金额为空。金额 `DECIMAL(18,2)`，币种按当前规则 CNY。
- 公开货源不得存在指定目标；指定司机/企业必须至少存在相应目标记录；`FreightTargets` 的目标类型与 DriverId/OrganizationId 二选一 CHECK，跨表可见范围一致性在提交审核事务中验证。
- 货源状态与审核状态分离；到期时间必须由查询/报价接口实时校验，不能仅依赖后台过期任务。
- 地址、联系人等敏感字段必须加密；公开接口只返回经授权的展示摘要。

### 6.2 报价

- `Quotations(FreightId, DriverId)` 唯一；同一司机撤回后重新报价复用同一主记录，历史动作写入 `QuotationRecords`。
- 固定价格模式下报价金额应与货主价格一致；议价模式允许协商；自由报价允许司机自主报价。
- 报价有效期必须在接受时实时校验。
- 成交事务校验货源、报价、有效期和货主权限；条件更新货源成交状态，创建订单、快照、初始状态历史，接受选中报价、使其他报价失效并写 Outbox，全部同一事务提交。

### 6.3 订单

- `Orders.FreightId` 唯一；`Orders.QuotationId` 可空，非空时过滤唯一；允许固定价直接接单不关联报价。
- 每订单一份 `OrderSnapshots`；成交时复制必要业务信息，创建后不可由普通业务接口覆盖。
- `OrderStatusRecords` 只追加，主表当前状态与最新历史一致。
- `OrderCancellationRecords` 保留多次申请历史；`IsActive` + `OrderId WHERE IsActive=1` 过滤唯一索引限制每单最多一条活动申请。
- 已完成订单不得取消；运输开始后取消必须双方协商；取消申请状态与订单生命周期状态分开。

**待恢复：** Orders、OrderSnapshots、OrderCancellationRecords 的历史字段统计与可恢复字段数量不一致；不得猜测补齐快照字段或取消字段。

## 7. DB09–DB10：运输与跟踪复核

**证据状态：** 6 张表已完成文档级逐表审查，但未执行 SQL Server 验证。

- `Transports.OrderId` 唯一；运输状态与订单状态、异常状态分离。
- `ActualDriverId` 当前文档基线为 NOT NULL；`ActualVehicleId` 允许准备阶段暂空，但进入运输中前必须确定车辆并验证车辆审核、货物要求及司机车辆授权。若未来允许先建运输再指派司机，需单独修改流程和字段可空性。
- `TransportDriverRecords`、`TransportVehicleRecords` 各自以 `IsCurrent=1` 过滤唯一索引保证每条运输最多一条当前关系；CHECK：当前行 `EndedAt IS NULL`，非当前行 `EndedAt IS NOT NULL`，结束时间不早于生效时间。
- 主表当前司机/车辆投影、旧历史行结束和新当前行插入必须同事务。
- `TransportNodeRecords.AttachmentCount` 为冗余字段，建议移除；保留则附件关联与计数更新必须同事务。
- `SupersedesNodeId` 禁止自指，必须指向同一运输节点并防止循环；更正/作废新增记录，不能覆盖原始事实。
- GPS 的 `GpsOccurredAt` 与 `ReceivedAt` 分开；运输期间且有效授权时采集，结束或撤回授权后停止；坐标/精度/速度/方向校验，设备标识最小化。
- `ConsentVersion` 单字段不足以证明授权事实。上线前必须明确可审计授权记录的来源、用户、运输、授权内容版本、授权时间和撤回事实；不擅自新增表，先评估复用现有授权/审计能力。
- GPS 保留期限需上线前完成隐私评估，不在本轮虚构天数。

## 8. DB11：签收与运输异常复核

**证据状态：** 5 张表已完成文档级审查。

- `ReceiptRecords` 增加 `IsCurrent`；分别对 OrderId 和 TransportId 考虑 `WHERE IsCurrent=1` 过滤唯一索引，确保当前签收唯一；同时校验 OrderId 与 TransportId 所属订单一致。
- `ReceiptResult`（正常/部分/拒绝）与 `ReceiptStatus`（待确认/已确认/有争议/已撤销）分离。
- 数量字段仅做非负和业务口径校验，不机械要求实际、破损、缺失、拒收数量互斥相加。
- 正常签收且货主确认、无阻断性异常后方可完成订单；部分签收、拒绝签收、有争议或未解决阻断异常不得直接完成。
- 拒绝签收不等于订单取消；取消必须走 DB08 流程。
- `TransportExceptions.ReceiptId` 非空时必须属于相同 OrderId/TransportId；`IsOrderBlocked` 只能由受控规则/授权角色调整并写入历史。
- `TransportExceptionAttachments.ExceptionRecordId` 非空时必须属于同一 ExceptionId；NULL 场景采用分过滤唯一索引或显式 AttachmentScope，不能依赖含糊的普通唯一索引。
- 异常处理结果不构成责任认定；历史记录只追加。

## 9. DB12：消息中心复核

**证据状态：** 5 张表已完成文档级审查。

- Notifications 主记录与 UserNotifications 每用户收件关系分离；`UserNotifications(NotificationId, UserId)` 唯一。
- 通知幂等范围统一建议为 `SourceEventType + SourceEventId + NotificationType`；不对 SourceEventId 单列全局唯一，不将接收 UserId 纳入通知主记录幂等键。
- 用户已读、删除、归档、置顶只影响用户关系行，不删除通知主记录，不影响其他用户。
- `NotificationTemplates(TemplateCode, TemplateVersion)` 唯一；已发布通知固化渲染后标题/正文，模板升级不回写历史通知。
- `NotificationDeliveryRecords` 当前模型按“每通知、每用户、每渠道一条可重试投递任务”理解；建议唯一范围 `(NotificationId, UserId, ChannelType)`，避免 `UserNotificationId` 可空时唯一性语义不清。若改成每次尝试一行，则需改变表粒度并重新设计，不能同时使用聚合计数覆盖历史的语义。
- `AttemptCount` 和 `LastAttemptAt` 不能完整审计每次尝试。V1.0 可保留一条任务记录并将尝试详情写受控结构化日志；若业务要求数据库级逐次审计，再新增独立尝试历史表并调整表总数。
- 发送前重新检查用户渠道设置、通知过期时间和重要通知强制规则；外部渠道失败不得影响核心业务事务。
- 重要交易/安全通知不能被普通偏好全部关闭；免打扰只可延迟允许延迟的通知。

## 10. DB13：系统基础设施复核

**证据状态：** 当前 OpenSpec 54 表基线中的 10 张表已有字段级工作稿，但仍有类型/唯一键/生命周期细节待落实。

### 10.1 SystemConfigurations

- 统一采用现有字段字典方案：`ScopeType`：1 全局、2 企业、3 用户；`ScopeId`：全局固定 0，企业/用户为对应主体 ID；三列 `(ConfigKey, ScopeType, ScopeId)` 唯一。
- 不采用近期对话中 `ScopeType=0 + ScopeId=NULL` 的另一套方案，除非后续明确迁移；避免同一字段同时存在两套枚举和 NULL 语义。
- `IsEncrypted=1` 时配置值必须为加密封装，并有密钥版本；密钥不得与密文存放在同一配置表；配置变更需版本递增、权限控制、审计和缓存失效。

### 10.2 FileRecords

- `FileNo` 唯一；`FileHash` 仅用于完整性/重复提示，不全局唯一，避免跨用户文件存在性泄露。
- 存储定位唯一范围应明确为 `StorageProvider + StorageContainer + StorageKey`。需解决 StorageContainer 可空语义，建议按存储提供方规范化容器值或使用明确的过滤索引。
- 文件状态与扫描状态分离；普通下载同时要求 FileStatus=可用、ScanStatus=通过，并重新校验业务对象权限。
- 文件记录若在哈希计算前创建，FileHash 可在上传处理中暂空，但转为可用前必须有值；若流程先计算再入库，则保持 NOT NULL。需与上传状态机统一。
- `EncryptionStatus` 不足以支持密钥轮换；加密文件需保存密钥版本。扫描完成时间、扫描引擎/结果摘要是否持久化需根据审计要求决定。
- 解绑业务附件不等于物理删除；清理任务检查所有有效业务引用、保留期限和隔离状态后才可删除。

### 10.3 OperationAuditRecords / LoginAuditRecords

- 保持当前文档名称，除非正式批准重命名；`OperationLogs`、`AuditLogs` 暂作为候选别名，不创建重复表。
- 业务操作审计与登录安全审计职责分开；均只追加。
- BeforeData/AfterData 仅保存字段白名单和脱敏摘要；禁止密码、验证码、Token、身份证/电话明文或完整密文进入日志。
- LoginAccount、IP、UserAgent、DeviceIdentifier 按最小必要原则保护，并制定访问和保留策略。

### 10.4 DictionaryTypes / DictionaryItems / AdministrativeRegions

- 保持 `DictionaryTypes` 当前文档名称；`Dictionaries` 暂为候选别名。
- DictionaryItems `(DictionaryTypeId, ItemCode)` 唯一；父子项通过 `(ParentItemId, DictionaryTypeId)` 复合关系保证同类型；禁止自指，循环由服务层/导入校验阻止。
- 每个字典类型最多一个启用默认项（过滤唯一索引）；核心业务状态枚举不得由普通字典维护。
- `AdministrativeRegions` 当前属于 54 表基线；RegionCode 唯一，导入需记录 DataVersion；行政区划更新不得回写历史订单快照。

### 10.5 BackgroundJobs / BackgroundJobExecutionRecords

- 保留独立 `BackgroundJobExecutionRecords`；每次实际执行单独留痕，避免覆盖任务定义表中的最近执行时间而丢失历史。
- HandlerName 只映射代码注册白名单；JobParameters 做 JSON Schema/业务校验，禁止任意反射执行。
- 同一 JobCode 并发策略、租约、超时和手动触发权限必须明确；执行状态、CompletedAt、耗时和计数应一致。

### 10.6 OutboxMessages

- `EventId` 唯一；业务数据与 Outbox 事件同库同事务提交；EventPayload 版本化、最小化并排除敏感明文。
- Worker 领取采用事务内原子更新/OUTPUT 或等效方式，不能先 SELECT 后无锁 UPDATE。
- 保留 `LockExpiresAt`，租约过期可恢复；增加随机 `LockToken`/fencing token 或等效领取代次，完成/失败更新必须同时校验状态、领取者、租约令牌和有效期，防止旧 Worker 覆盖新 Worker。
- 重试采用上限和退避；达到上限进入死信/终止状态并告警；消费者按 EventId 幂等。

## 11. 全库跨模块 P0 修订清单

1. 保持 54 表基线并解决 DB13 表清单/命名差异；未批准前不得新增/删除/重命名表。
2. 恢复 DB01–DB08 原始字段资料，逐字段核对类型、长度、NULL、默认值、索引和外键。
3. 统一所有时间 UTC `DATETIME2(3)`、金额/重量/坐标类型、业务编号长度例外和 ROWVERSION 使用规则。
4. 明确所有外键删除行为，核心交易、历史、审计和文件引用禁止级联删除。
5. 落实当前签收、活动取消申请、当前司机/车辆、司机证件/车辆证件当前版本过滤唯一索引。
6. 落实货源目标二选一、车辆所有者二选一、字典父子同类型、异常附件归属等 CHECK/复合外键或事务校验。
7. 统一通知主记录幂等键及投递任务唯一粒度。
8. 统一文件存储定位唯一范围、文件扫描与可用状态、引用检查和物理清理。
9. 统一系统配置作用域值及 ScopeId 哨兵规则。
10. 落实 Outbox 原子领取、租约恢复、fencing token 和消费者幂等。
11. 统一敏感字段加密封装/密钥版本，日志、通知、Outbox 和错误摘要最小化。
12. 明确 GPS 授权证据、访问控制和保留期限；未完成前不得将定位采集扩展到运输业务范围之外。

## 12. P1 建议与 P2 暂缓

### P1 建议

- 为增长型 GPS、审计、通知投递、任务执行和 Outbox 表建立保留/归档策略，但保留期限应根据业务和适用法规确定。
- 对通知投递尝试建立独立审计流水的需求做容量和审计评估；V1.0 暂不擅自新增表。
- 对 FileRecords 扫描元数据、加密密钥版本和文件引用清理建立可观测性。
- 对复合外键、过滤索引和热点查询进行目标 SQL Server 执行计划验证。
- 对业务编号超过 32 字符的例外逐表登记。

### P2 暂缓

- 独立 GPS 时序数据库/分区表、独立消息代理、通用工作流引擎、完整文件版本平台、独立 Inbox 表和强制 API 请求日志数据库表仍不纳入 V1.0。
- `FileReferences` 暂不加入 54 表基线；若未来引入，需评估是否替代显式附件关联、如何迁移现有引用以及物理清理扫描逻辑。

## 13. DDL 门槛与验证状态

**正式 DDL 门槛：不通过。** 阻断原因：

- DB01–DB03 缺完整原始逐字段字典；
- DB04–DB08 字段资料不完整，字段统计/快照结构有缺失；
- DB09–DB13 仍有字段类型、唯一键范围、状态/租约、加密封装和表清单差异；
- SQL Server 目标版本/兼容级别、全部 FK/CHECK/索引和数据保留策略尚未最终确认。

本轮仅完成文档级第二轮复核和 OpenSpec 文档更新；没有生成 SQL Server DDL，没有执行 EF Core Migration，没有连接目标 SQL Server，没有运行数据库集成测试，也没有运行 OpenSpec CLI validate。不得将本轮文档复核描述为数据库执行验证通过。
