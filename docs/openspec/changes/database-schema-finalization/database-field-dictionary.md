# 城际物流平台 V1.0 数据库字段字典（撮合平台范围版）

> 当前版本：字段字典工作稿 / 非 DDL 定稿。依据现有 OpenSpec 文档与已明确的用户决策编制。
> 历史逻辑表基线 54 张；DB02 两张企业表暂缓；当前 V1.0 实施范围按 52 张逻辑表计算。TransportLocationRecords 属 52 张范围内的可选/暂缓能力，不代表首发必须建表。
> 字段证据等级和缺口见 `db01-db08-field-recovery-register.md`；DB09–DB13 逐表字段审查见 `db09-db13-field-audit.md`。

## 1. 全局字段类型规范

| 数据语义 | SQL Server 类型 | 规则 |
|---|---|---|
| 主键/外键 | BIGINT IDENTITY(1,1) / BIGINT | 业务编号与主键分离 |
| 业务编号 | 默认 VARCHAR(32) | 更长须登记理由；既有 NVARCHAR 例外不得无证据改型 |
| 中文文本 | NVARCHAR(n) | 长正文/JSON 才用 NVARCHAR(MAX) |
| 金额 | DECIMAL(18,2) + CHAR(3) | 不用浮点数 |
| 重量/体积 | DECIMAL(18,3) | 单位需明确 |
| 经纬度 | DECIMAL(10,7) | 纬度 -90..90，经度 -180..180 |
| UTC 时间 | DATETIME2(3) | 统一 UTC |
| 状态/类型 | TINYINT | 固定枚举和合法状态迁移 |
| 布尔 | BIT | 显式 NULL/默认值 |
| 并发令牌 | ROWVERSION | 仅可更新主表 |
| IP | VARCHAR(45) | IPv4/IPv6 |
| 加密字段 | VARBINARY(MAX) 候选 | 密文封装、算法和 KeyVersion 必须统一 |
| 哈希 | VARCHAR(128) 工作稿 | 算法/编码必须明确；不得推断具体算法 |

## 2. 当前表范围总览

| 模块 | 历史表数 | 当前 V1.0 实施 | 范围 |
|---|---:|---:|---|
| DB01 用户认证 | 3 | 3 | 纳入 |
| DB02 企业组织 | 2 | 0 | 暂缓 |
| DB03 平台权限 | 4 | 4 | 纳入（个人用户平台 RBAC） |
| DB04 司机 | 4 | 4 | 纳入 |
| DB05 车辆 | 4 | 4 | 纳入（个人车辆资料/授权） |
| DB06 货源 | 4 | 4 | 纳入 |
| DB07 报价 | 3 | 3 | 纳入 |
| DB08 订单 | 4 | 4 | 纳入 |
| DB09–DB10 运输跟踪 | 6 | 6 | 轻量纳入；GPS 表可选/暂缓 |
| DB11 签收异常 | 5 | 5 | 轻量纳入 |
| DB12 消息中心 | 5 | 5 | 纳入 |
| DB13 系统基础设施 | 10 | 10 | 纳入 |
| **合计** | **54** | **52** | DB02 两表暂缓 |

## 3. 逐表实施状态与字段证据

| 模块 | 表 | V1.0 状态 | 字段证据状态 | 主要缺口/说明 |
|---|---|---|---|---|
| DB01 | Users | 纳入 | A | 后续 13 字段版已恢复；早期 11 字段版不得混用 |
| DB01 | UserIdentities | 纳入 | B | 历史统计 12，字段名恢复 11，缺 1 |
| DB01 | UserSessions | 纳入 | B | 10 个字段名已恢复；类型/NULL/轮换细节待核 |
| DB02 | Organizations | 暂缓 | 不适用 | 不进入 V1.0 建库 |
| DB02 | OrganizationMembers | 暂缓 | 不适用 | 不进入 V1.0 建库 |
| DB03 | Roles | 纳入 | C | 字段统计 8/12/13 多版本冲突 |
| DB03 | Permissions | 纳入 | C | 字段统计 9/13/14 多版本冲突 |
| DB03 | UserRoles | 纳入 | B/C | 授权历史字段有候选，完整字段未恢复；不含组织作用域 |
| DB03 | RolePermissions | 纳入 | C | 完整字段/创建时间定义待恢复 |
| DB04 | Drivers | 纳入 | C | 身份证密文名称/类型冲突，完整字段缺失 |
| DB04 | DriverCertificates | 纳入 | C | 证件字段/版本/状态列需恢复 |
| DB04 | DriverAuditRecords | 纳入 | C | 审核历史字段未完整恢复 |
| DB04 | DriverCertificateAuditRecords | 纳入 | C | 审核历史字段未完整恢复 |
| DB05 | Vehicles | 纳入 | B | 个人模式仅 OwnerUserId；字段统计仍有缺口 |
| DB05 | VehicleCertificates | 纳入 | C | 证件字段/密文类型/状态定义待恢复 |
| DB05 | VehicleCertificateAuditRecords | 纳入 | C | 审核历史字段待恢复 |
| DB05 | DriverVehicles | 纳入 | B/C | 历史 16 字段，仅恢复 15 个字段名 |
| DB06 | Freights | 纳入 | B/C | 价格/状态/归属约束已知，完整字段待恢复 |
| DB06 | FreightTargets | 纳入 | B/C | 仅指定司机；字段与公开/指定范围约束待恢复 |
| DB06 | FreightAttachments | 纳入 | C | 附件字段待恢复 |
| DB06 | FreightAuditRecords | 纳入 | C | 审核历史字段待恢复 |
| DB07 | Quotations | 纳入 | B | 18 个字段名已恢复，历史统计 19，缺 1 |
| DB07 | QuotationRecords | 纳入 | B | 恢复字段数量与历史统计冲突，枚举需恢复 |
| DB07 | QuotationAttachments | 纳入 | B | 6 个字段名已恢复，类型/约束需原稿核验 |
| DB08 | Orders | 纳入 | C | 核心唯一性/状态规则已知，完整字段待恢复 |
| DB08 | OrderSnapshots | 纳入 | D | 历史统计 36，完整字段缺失 |
| DB08 | OrderStatusRecords | 纳入 | C | 状态历史字段待恢复 |
| DB08 | OrderCancellationRecords | 纳入 | D | 历史统计 20，字段缺失 |
| DB09 | Transports | 轻量纳入 | 工作稿 | 司机可空性、时间投影/GPS 字段待定 |
| DB09 | TransportDriverRecords | 轻量纳入 | 工作稿 | 当前记录唯一、有效期 CHECK 和是否允许变更待定 |
| DB10 | TransportVehicleRecords | 轻量纳入 | 工作稿 | 当前记录唯一、与主表车辆 NULL 语义待定 |
| DB10 | TransportNodeRecords | 轻量纳入 | 工作稿 | 精简节点枚举；移除 AttachmentCount 候选 |
| DB10 | TransportNodeAttachments | 可选附件 | 工作稿 | 关联唯一、文件访问权限复核 |
| DB10 | TransportLocationRecords | 可选/暂缓 | 工作稿 | GPS 默认不启用；授权证据和保留策略未定 |
| DB11 | ReceiptRecords | 轻量纳入 | 工作稿 | 数量口径、跨表归属和当前版本约束待定 |
| DB11 | ReceiptAttachments | 可选附件 | 工作稿 | 附件类型枚举/访问控制待确认 |
| DB11 | TransportExceptions | 轻量纳入 | 工作稿 | 只记录协商，不做责任认定/理赔 |
| DB11 | TransportExceptionRecords | 轻量纳入 | 工作稿 | 状态迁移矩阵待定 |
| DB11 | TransportExceptionAttachments | 可选附件 | 工作稿 | NULL 唯一语义、复合归属待定 |
| DB12 | Notifications | 纳入 | 工作稿 | 去除企业关联/企业发送者分支；来源事件幂等索引待定 |
| DB12 | UserNotifications | 纳入 | 工作稿 | 每通知每用户唯一；ReadStatus/ReadAt 一致性 |
| DB12 | NotificationTemplates | 纳入 | 工作稿 | 模板编码+版本唯一 |
| DB12 | NotificationDeliveryRecords | 纳入 | 工作稿 | 每用户每渠道一任务；逐次尝试由结构化日志承担 |
| DB12 | UserNotificationSettings | 纳入 | 工作稿 | 用户/类别/渠道唯一，重要通知不可全部关闭 |
| DB13 | SystemConfigurations | 纳入 | 工作稿 | V1.0 全局/用户作用域；旧编码迁移待定 |
| DB13 | FileRecords | 纳入 | 工作稿 | 移除企业上传者；StorageContainer NULL 唯一语义、哈希时点待定 |
| DB13 | OperationAuditRecords | 纳入 | 工作稿 | 移除企业字段；审计脱敏和保留期待定 |
| DB13 | LoginAuditRecords | 纳入 | 工作稿 | 凭据禁止入日志；账号/IP/设备标识最小化 |
| DB13 | DictionaryTypes | 纳入 | 工作稿 | 核心状态不得由普通字典改义 |
| DB13 | DictionaryItems | 纳入 | 工作稿 | 父子同类型复合关系、单默认项索引待定 |
| DB13 | AdministrativeRegions | 纳入 | 工作稿 | 只用于地点选择；不做 GIS 路线规划 |
| DB13 | BackgroundJobs | 纳入 | 工作稿 | Handler 白名单、参数 schema、并发策略 |
| DB13 | BackgroundJobExecutionRecords | 纳入 | 工作稿 | 每次执行单独留痕，保留期待定 |
| DB13 | OutboxMessages | 纳入 | 工作稿 | 建议补 LockToken/fencing token；当前不是已恢复字段 |

## 4. DB01–DB08 逐列恢复结果

字段名和可恢复线索见 `db01-db08-field-recovery-register.md`。当前已恢复但仍需原稿确认的字段/线索包括：
- Users 后续 13 字段版本。
- UserIdentities 11 个字段名称（历史 12 个，缺 1）。
- UserSessions 10 个字段名称。
- Vehicles 约 20 个字段线索（历史约 21，缺口待核）。
- Quotations 18 个字段名称（历史 19，缺 1）。
- QuotationRecords 11 个字段名称（历史统计 10，版本冲突）。
- QuotationAttachments 6 个字段名称。
其余表以关系/约束级信息为主，不能补造字段。

## 5. DB09–DB13 字段级审查的当前有效裁剪

### 企业字段/企业分支移除
- DB03 UserRoles 不含 OrganizationId/组织作用域。
- DB05 Vehicles 不含 OwnerOrganizationId。
- DB06 FreightTargets 不含企业目标类型/OrganizationId。
- DB12 Notifications 不含 RelatedOrganizationId、企业 SenderType。
- DB13 FileRecords 不含 UploadOrganizationId。
- DB13 OperationAuditRecords 不含 OrganizationId。
- DB13 SystemConfigurations 仅 ScopeType=1 全局、2 用户，ScopeId 全局固定 0。

### 轻量化字段
- Transports LastLatitude/LastLongitude/LastLocationAt：GPS 暂缓时不进入核心字段集。
- TransportNodeRecords AttachmentCount：冗余字段，当前移除候选。
- TransportLocationRecords：可暂缓；不启用持续追踪。
- TransportExceptions：不包含责任比例、赔付金额、理赔状态等字段。
- ReceiptRecords 坐标：可选，不强制定位。

## 6. DB09–DB13 类型/NULL/默认值/约束审查

| 表 | 字段/约束 | 当前审查意见 | 状态 |
|---|---|---|---|
| Transports | ActualDriverId | NOT NULL 与成交时司机是否已确定需统一 | 阻断 |
| Transports | ActualVehicleId | 准备阶段 NULL、运输开始前必填 | 待定 |
| Transports | 时间字段 | 与 TransportNodeRecords 事实重复，投影字段需标识 | 阻断 |
| Transports | GPS 主表字段 | GPS 暂缓时移除核心要求 | 建议移除 |
| TransportDriverRecords | IsCurrent/EndedAt | 过滤唯一 + 当前/历史 CHECK | 待 DDL |
| TransportVehicleRecords | IsCurrent/EndedAt | 与车辆准备阶段 NULL 语义统一 | 阻断 |
| TransportNodeRecords | AttachmentCount | 冗余，当前移除 | 建议移除 |
| TransportNodeRecords | SupersedesNodeId | 同运输、自指/循环保护 | 待落实 |
| TransportLocationRecords | ConsentVersion | 单字段不能证明授权 | 阻断 GPS 上线 |
| ReceiptRecords | IsCurrent | OrderId 当前记录过滤唯一；TransportId 需一致 | 待 DDL |
| ReceiptRecords | 件数 | 非负；不得未经定义机械相加 | 业务待定 |
| TransportExceptions | OrderId/TransportId/ReceiptId | 必须同一订单/运输归属 | 阻断 |
| TransportExceptionAttachments | ExceptionRecordId | NULL 唯一语义与复合归属 | 阻断 |
| Notifications | SourceEventType/SourceEventId | 组合幂等，非空过滤唯一 | 待 DDL |
| UserNotifications | NotificationId/UserId | 组合唯一 | 待 DDL |
| NotificationDeliveryRecords | UserNotificationId/ChannelType | 每用户每渠道一任务，重试更新同一行 | 待 DDL |
| SystemConfigurations | ScopeType/ScopeId | 1全局、2用户；旧编码需数据迁移 | 阻断 |
| FileRecords | StorageContainer/StorageKey | NULL 容器的唯一性语义未定 | 阻断 |
| FileRecords | FileHash | 算法/编码及生成时点待定 | 阻断 |
| FileRecords | FileStatus/ScanStatus | 状态分离；可用且扫描通过才可下载 | 待 DDL |
| OperationAuditRecords | 敏感 JSON | 字段白名单/脱敏，禁止凭据 | 待落实 |
| DictionaryItems | ParentItemId | 父项同类型、禁止循环 | 待落实 |
| BackgroundJobs | HandlerName/JobParameters | 白名单处理器、schema 校验 | 待落实 |
| OutboxMessages | LockExpiresAt/LockToken | 租约恢复 + fencing token；LockToken 为新增建议 | 阻断 |

## 7. 跨模块关系和事务边界

1. Freight → Order：FreightId 唯一；成交事务条件更新货源、接受报价、创建订单/快照/初始状态历史、Outbox 同事务提交。
2. Quotation → Order：QuotationId 非空过滤唯一；固定价格直接成交可空。
3. Order → Transport：Transports.OrderId 唯一。
4. Transport → Driver/Vehicle：当前司机/车辆投影与历史记录同事务更新；变更时校验司机/车辆审核及授权。
5. Order/Transport → Receipt：当前签收版本唯一；OrderId 与 TransportId 归属一致。
6. Exception → Receipt/Transport/Order：跨表归属一致，不能仅靠互相独立的单列 FK。
7. Notification → UserNotification → Delivery：通知主记录、每用户收件和每渠道投递任务粒度分离。
8. BusinessAttachment → FileRecord：下载时重新授权；任何业务引用存在时不得物理删除文件。
9. BusinessTransaction → Outbox：同库同事务写入，Worker 原子领取、租约恢复、fencing token、消费者幂等。

## 8. 尚未完成、不得误标为已完成的项目

- DB01–DB08 原始完整字段稿仍需提供/检索；本文件不等同于完整字段恢复。
- DB09–DB13 仍有 P0 阻断问题，字段类型/NULL/默认值/索引/复合关系未全部定稿。
- SQL Server 版本/兼容级别未锁定。
- 没有执行 SQL Server DDL、EF Core Migration 或集成测试。
- 没有运行 OpenSpec CLI validate。
- 因此 DDL 门槛：**不通过**。
