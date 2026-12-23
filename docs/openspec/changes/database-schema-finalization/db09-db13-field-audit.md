# DB09–DB13 字段级复核与定稿前差异清单

> 本文逐表审查现有字段字典工作稿。字段名称/类型只有在原字段字典明确列出时才视为“工作稿已记录”；本轮不声称 SQL Server 实测验证，不自动把候选字段升级为正式字段。

## 1. DB09–DB10 运输与跟踪（6 表）

### Transports
- 保留：Id、TransportNo、OrderId、TransportStatus、ActualDriverId、ActualVehicleId、必要业务时间、CreatedAt/UpdatedAt、RowVersion。
- 撮合平台裁剪：LastLatitude、LastLongitude、LastLocationAt 不作为核心主表字段要求；GPS 首发暂缓时建议从 V1.0 主字段字典移除。PlannedLoadingAt、EstimatedArrivalAt 可保留为双方约定展示信息，但不接入排程引擎。
- 重复事实问题：ActualLoadingAt、DepartedAt、ActualArrivalAt、StartedAt、CompletedAt 与 TransportNodeRecords 的事件时间可能重复。决策建议：TransportNodeRecords 作为事件事实来源；主表仅保留确实用于高频查询的投影时间，并由同一事务更新。最终字段清单需标注“投影字段”，不可双事实写入。
- 类型/约束：时间 DATETIME2(3) UTC；TransportNo VARCHAR(32)；OrderId 唯一 FK；ActualDriverId NOT NULL 的历史工作稿需核验订单创建时是否一定已确定司机。若成交订单已选定司机则可 NOT NULL；若固定价直接接单仍未确认司机则需允许暂空，必须与成交流程一致。
- CHECK：TransportStatus 枚举、CompletedAt >= StartedAt；坐标字段如移除则不需要坐标 CHECK。
- 索引：UQ TransportNo、UQ OrderId；状态+计划装货时间、司机+状态+创建时间索引需用实际查询确认。

### TransportDriverRecords
- 保留目的：实际司机变更历史；不是排班/司机派遣。
- 字段工作稿的关键约束：TransportId、DriverId、ChangeType、IsCurrent、EffectiveAt、EndedAt；当前记录过滤唯一 `(TransportId) WHERE IsCurrent=1`。
- CHECK：IsCurrent=1 时 EndedAt IS NULL；IsCurrent=0 时 EndedAt IS NOT NULL；EndedAt >= EffectiveAt。
- 并发：当前记录结束、新当前记录插入、Transports.ActualDriverId 投影更新同一事务。
- 需确认：如果 V1.0 不允许司机变更，可简化为成交时锁定司机并将历史表作为初始关系记录；不要把变更历史扩展成排班能力。

### TransportVehicleRecords
- 保留目的：实际使用车辆关联历史；不是车队调度。
- 当前记录过滤唯一 `(TransportId) WHERE IsCurrent=1`；时间区间 CHECK 同司机历史。
- 车辆可在准备阶段暂空，但进入运输中前必须确定；如当前模型要求每条运输一条当前车辆记录，需与 Transports.ActualVehicleId NULL 语义统一。
- 司机与车辆授权有效期应在确认/变更时校验。

### TransportNodeRecords
- 保留：运输关键节点记录、发生时间、提交时间、操作者/来源、说明、纠正/作废关系等已在原字段稿中列出的字段。
- 撮合平台精简：不把完整 TMS 的多阶段节点作为强制流程；节点类型以少量关键里程碑为准，枚举需与订单/运输状态矩阵一致。
- 删除候选：AttachmentCount 为冗余计数，当前不进入正式字段字典。
- 更正：SupersedesNodeId 不得自指，必须同 TransportId；循环检测由应用服务/事务逻辑完成；更正/作废新增记录，不覆盖原事实。
- 索引：`(TransportId, OccurredAt)` 或 `(TransportId, NodeOccurredAt)` 需按实际字段名统一；不要在不同文档混用时间列名。

### TransportNodeAttachments
- 保留：TransportNodeId、FileId、AttachmentType、SortOrder、CreatedAt 等附件关联字段（具体列以当前字段表为准）。
- 唯一：同一节点同一文件不可重复；FileId 索引按下载/引用清理查询需要确定。
- 安全：附件下载重新校验订单/运输参与权限；附件记录删除不直接删除 FileRecords 文件。

### TransportLocationRecords（可选/可暂缓）
- V1.0 首发默认不启用持续 GPS；可暂缓建表。不得作为货源、报价、成交、订单完成的前置条件。
- 如启用，最小字段建议：TransportId、DriverId、Latitude、Longitude、Accuracy、GpsOccurredAt、ReceivedAt、LocationSource；所有字段必须有明确业务用途。
- 默认不纳入：Altitude、Speed、Direction、DeviceIdentifier；减少定位和设备隐私采集。
- ConsentVersion 单字段不足以证明有效授权。GPS 启用前须有可审计授权事实：授权人、授权对象、目的、范围、版本、授权时间、撤回时间/事件及访问控制。
- 时间和坐标：DATETIME2(3) UTC、DECIMAL(10,7)，坐标 CHECK；采集频率、保留期、查询权限须先定。
- GPS 记录不作为运输状态真相，不回写订单状态。

## 2. DB11 签收与异常（5 表）

### ReceiptRecords
- 关键字段工作稿：OrderId、TransportId、ReceiptResult、ReceiptStatus、IsCurrent、收货人信息密文、数量分类、提交/确认人和时间、可选坐标、RowVersion。
- 索引：`(OrderId) WHERE IsCurrent=1`；建议 `(TransportId) WHERE IsCurrent=1`。必须以复合关系/事务保证 OrderId、TransportId 指向同一订单。
- 数量：ExpectedPackageCount、ActualReceivedCount、DamagedCount、MissingCount、RejectedCount 均须非负；分类可能重叠，当前不得强制相加等于预期件数。字段名“ActualReceivedCount”是否包含破损件需由业务定义明确。
- 状态：ReceiptResult 与 ReceiptStatus 分离；正常结果且货主确认、无阻断异常才可完成订单；部分/拒绝/争议不得直接正常完成。
- 坐标为可选，不强制签收定位。

### ReceiptAttachments
- 唯一 `(ReceiptId, FileId)`；AttachmentType 枚举需保持受控；FileId → FileRecords；下载重新授权。

### TransportExceptions
- OrderId、TransportId 必须属于同一订单；ReceiptId 非空时还须属于相同 OrderId/TransportId。
- ExceptionType、ExceptionLevel、ExceptionStatus 使用受控枚举；`IsOrderBlocked` 只能由受控规则/有权限人员调整并留痕。
- 只记录异常上报、协商和处理进展，不设置责任比例、赔付金额、保险理赔状态或平台责任结论。
- Latitude/Longitude 可选，不强制异常现场定位。

### TransportExceptionRecords
- 只追加；状态更新与历史记录同事务。
- ActionType、PreviousStatus、CurrentStatus、OperatorType 必须有固定枚举/迁移矩阵；不能只定义数值范围而没有动作合法迁移。
- 系统操作者 OperatorUserId 可空的条件需明确，不能将所有用户操作均设为 NULL。

### TransportExceptionAttachments
- `(ExceptionId, ExceptionRecordId, FileId)` 的 NULL 语义必须通过两组过滤唯一索引或显式 AttachmentScope 解决。
- ExceptionRecordId 非空时必须与 ExceptionId 属于同一异常，建议复合候选键/复合 FK。
- 文件下载重新授权；解绑附件不物理删除文件。

## 3. DB12 消息中心（5 表）

### Notifications
- V1.0 移除 RelatedOrganizationId；SenderType 不包含企业发送者分支。
- SourceEventType + SourceEventId + NotificationType 作为来源事件幂等范围；只对非空来源事件建立过滤唯一索引。
- BusinessType/BusinessId 只作业务引用，打开时重新校验权限。
- Content 是渲染后快照，不应在通知生成后因模板变化而重写；不得包含无必要的敏感地址/联系方式。

### UserNotifications
- `(NotificationId, UserId)` 唯一；已读、归档、置顶、用户删除仅影响个人关联行。
- DeliveryStatus 的语义需与 NotificationDeliveryRecords 分开：建议前者表示收件关系生成/失效，不重复表达外部渠道发送状态。
- ReadAt 与 ReadStatus 一致性需 CHECK/应用服务保证。

### NotificationTemplates
- `(TemplateCode, TemplateVersion)` 唯一；TemplateVersion > 0；模板变量白名单校验。
- 历史通知保存渲染结果。

### NotificationDeliveryRecords
- V1.0 表粒度为“每通知、每用户、每渠道一条可重试任务”，唯一键统一为 `(UserNotificationId, ChannelType)`；如果 UserNotificationId 必须非空，则维持 NOT NULL。
- AttemptCount/LastAttemptAt 只描述聚合状态，不等于逐次数据库审计；逐次尝试写受控结构化日志。若未来要求数据库逐次审计，需新增表并另行批准。
- AttemptCount >=0、MaxAttemptCount>0、AttemptCount <= MaxAttemptCount（如达到上限状态需终止/死信）；NextRetryAt 仅在可重试状态有意义。
- 外部渠道发送失败不回滚撮合成交事务。

### UserNotificationSettings
- `(UserId, NotificationCategory, ChannelType)` 唯一；枚举受控。
- 安全/重要交易通知不可被用户普通偏好全部关闭；免打扰只延迟允许延迟的消息。

## 4. DB13 系统基础设施（10 表）

### SystemConfigurations
- V1.0 ScopeType 仅 1=全局、2=用户；ScopeId 全局固定 0，用户范围为 UserId；唯一 `(ConfigKey, ScopeType, ScopeId)`。
- 旧稿 1=全局、2=企业、3=用户与当前两类枚举冲突。上线前必须盘点是否存在旧数据并制定映射（旧 1→新 1；旧 3→新 2；旧 2 企业数据暂缓迁移/归档），不得只改 CHECK。
- IsEncrypted=1 时必须有 EncryptionKeyVersion；加密密钥不存此表。配置变更需审计和缓存失效。

### FileRecords
- 移除 UploadOrganizationId；UploadUserId 为个人上传主体。
- FileHash 不设全局唯一；哈希算法/编码须明确，SHA-256 等具体算法不能只凭 VARCHAR(128) 推断。
- 存储定位唯一范围 `(StorageProvider, StorageContainerNormalized, StorageKey)`。当前 StorageContainer 可 NULL，与普通三列唯一索引语义冲突；DDL 前须选一：规范化非空哨兵值，或建立针对 NULL/非 NULL 的过滤唯一索引。
- FileHash 当前工作稿 NOT NULL；若上传流程先创建记录后算哈希，需改为上传处理中可 NULL、转可用前必须非 NULL 的受控状态规则；若先算哈希后入库则可保持 NOT NULL。
- FileStatus 工作稿状态 0–4 与 database-review 中旧版 0–5 不一致；本轮统一以字段字典 0待处理、1可用、2隔离、3待删除、4已删除为当前候选，旧版“5上传失败”是否单独状态待核原稿/上传流程。ScanStatus 独立。
- EncryptionStatus 不足以支持轮换；文件加密需 EncryptionKeyVersion 或受控密钥元数据，字段是否已存在需原稿确认。
- FileStatus=可用且 ScanStatus=通过才可下载，且下载时重验业务权限。

### OperationAuditRecords
- 移除 OrganizationId；保留 UserId/OperatorType、模块、操作、业务对象、脱敏前后摘要、IP/UA、RequestId、结果和时间等字段。
- BeforeData/AfterData 必须字段白名单及脱敏；不存密码、验证码、Token、身份证/手机号明文或完整密文。
- 只追加；关键业务审计与业务事务同事务写入或通过 Outbox 保证。

### LoginAuditRecords
- 只追加；禁止凭据原文。LoginAccount 应脱敏或使用可控摘要检索；DeviceIdentifier 最小化。
- IP、UA、失败原因等制定访问权限和保留策略。

### DictionaryTypes / DictionaryItems
- 保留表名，不改为 Dictionaries。
- DictionaryItems `(DictionaryTypeId, ItemCode)` 唯一；父项必须属于相同 DictionaryTypeId，推荐复合 FK；禁止自指，循环由服务层/导入校验阻止。
- 每类最多一个启用默认项，过滤唯一索引。
- 核心状态枚举不交由普通字典任意修改。

### AdministrativeRegions
- 保留在十表基线；RegionCode 唯一；DataVersion 非空；导入更新不回写订单快照。
- 仅支撑起讫地选择，不建设 GIS 路线规划。

### BackgroundJobs / BackgroundJobExecutionRecords
- 保留定义表和每次执行历史表两张；HandlerName 白名单；JobParameters 结构校验。
- ExecutionStatus、CompletedAt、DurationMilliseconds、处理计数之间的一致性需由 CHECK 可表达部分 + 应用事务保证。
- 多实例任务领取需原子锁定/租约；手动触发须授权和审计。

### OutboxMessages
- EventId 唯一；EventPayload 版本化、最小化，不含敏感明文。
- 字段字典当前有 LockExpiresAt，但缺少可证明领取代次的字段；建议增加 LockToken UNIQUEIDENTIFIER 或等效 fencing token。此为新增字段建议，不得伪装成历史已恢复字段。
- 领取使用原子更新；完成/失败更新需校验 EventId、LockedBy、LockToken、租约有效性，防止旧 Worker 覆盖新 Worker。
- 重试上限、退避、死信/告警、消费者 EventId 幂等。

## 5. DDL 前阻断问题（第二阶段状态）

| 优先级 | 问题 | 第二阶段决策文件 | 当前状态 |
|---|---|---|---|
| P0 | Transports 实际司机字段可空性 | `db09-db13-p0-design-decisions.md` §2 | 设计已收敛：司机 NOT NULL，车辆准备阶段可空 |
| P0 | 运输主表时间字段与节点事件重复 | 同文件 §3 | 设计已收敛：节点是事实源，主表为投影 |
| P0 | 签收数量口径 | 同文件 §4 | 设计已收敛：实到件为母集，破损/拒收为子集 |
| P0 | OrderId/TransportId/ReceiptId/ExceptionId 跨表归属 | 同文件 §5 | 复合候选键/FK 设计已收敛，待 DDL 验证 |
| P0 | 配置作用域旧编码迁移 | 同文件 §6 | 映射已收敛，待真实数据盘点及脚本 |
| P0 | 文件存储容器 NULL 唯一语义 | 同文件 §7 | StorageContainer NOT NULL，空字符串表示默认容器 |
| P0 | Outbox fencing token | 同文件 §8 | 新增 LockToken UNIQUEIDENTIFIER，待并发测试 |
| P1 | GPS 首发开关与授权证据 | 原设计维持 | 首发暂缓 |
| P1 | FileHash 生成时点、上传失败状态 | 原设计维持 | 待上传状态机定稿 |
| P1 | 通知投递任务粒度 | 原设计维持 | 每用户每渠道一任务 |
| P1 | 司机/车辆是否允许成交后变更 | 原设计维持 | 待进一步业务确认 |
| P1 | 审计/任务/通知/Outbox 保留期 | 原设计维持 | 待数据生命周期策略 |

> “设计已收敛”不代表 DDL 已验证或阻断项全部关闭。数据迁移、字段映射、SQL Server 约束和集成测试完成前，DDL 门槛仍不通过。

## 6. 本轮结论

- DB09–DB13 的现有字段表已逐表完成文档级复核，并列出字段裁剪、类型/NULL/默认值冲突、索引和跨表约束问题。
- DB09–DB13 仍不具备直接生成最终 DDL 的条件。
- TransportLocationRecords 仍是可选/暂缓；不因保留逻辑表目录而启用 GPS 采集。
- DB12、DB13 旧企业字段已从 V1.0 当前字段模型中排除。
