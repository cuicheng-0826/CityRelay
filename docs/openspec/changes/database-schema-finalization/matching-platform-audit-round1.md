# 信息撮合平台 V1.0：DB01–DB13 第一轮逐表范围复核

> 复核依据：当前 OpenSpec 中的 54 张逻辑表历史基线、已确认的个人用户模式，以及“平台只提供信息撮合和轻量级过程协同、不承担承运”的 V1.0 定位。
>
> 本文是**范围与逻辑职责复核**，不是对所有字段原始证据的最终确认。字段证据不足的内容继续标记待恢复/待确认；不推测补造字段，不代表 DDL 可生成。

## 1. 本轮结论

1. DB01–DB13 的历史逻辑表基线仍为 54 张；DB02 的 2 张企业表暂缓，因此当前实施范围按 52 张计算。
2. 撮合平台不等于只保留货源和报价。DB08 订单、DB09–DB11 的轻量级成交后信息记录仍服务于双方交易协同和事实留痕，应保留必要部分。
3. 不把运输记录扩展为平台承运、车队调度、持续 GPS 轨迹、TMS、运费结算或理赔系统。
4. DB09–DB10 中 GPS 定位记录表属于可选能力；默认不作为货源发布、报价、成交、订单完成的前置条件。若 V1.0 首发不启用 GPS，可暂缓该表的实际建表，但保留历史逻辑目录。
5. DB01–DB08 的原始字段字典仍不完整；DB09–DB13 虽有字段工作稿，仍需逐项修正重复字段、过度运营化字段和约束矛盾。
6. 本轮不生成 SQL DDL、不创建 EF Core Migration、不宣称数据库测试或 OpenSpec CLI 校验通过。

## 2. 表级范围判定

判定标签：
- **纳入**：属于 V1.0 撮合闭环或平台基础支撑。
- **纳入（轻量）**：只保留成交后必要的信息记录和双方协同。
- **可选/可暂缓**：不阻断核心撮合闭环，按首发实际需要启用。
- **暂缓**：当前版本明确不建设。
- **排除复杂能力**：不是删除整张表，而是禁止将表扩展成该类系统能力。

| 模块 | 表 | V1.0 判定 | 复核意见 |
|---|---|---|---|
| DB01 | Users | 纳入 | 个人账户、资料、账号状态；不得依赖企业组织字段 |
| DB01 | UserIdentities | 纳入 | 支持手机号/外部身份等认证标识；命名空间唯一性须规范化 |
| DB01 | UserSessions | 纳入 | 会话与 Refresh Token 摘要管理；不存 Token 原文 |
| DB02 | Organizations | 暂缓 | 企业组织功能不在当前范围 |
| DB02 | OrganizationMembers | 暂缓 | 企业成员关系不在当前范围 |
| DB03 | Roles | 纳入 | 仅平台后台角色；司机/货主不是系统角色 |
| DB03 | Permissions | 纳入 | 后台功能权限定义，API 必须执行服务端授权 |
| DB03 | UserRoles | 纳入 | 仅个人用户与平台角色的授权关系；清除组织作用域 |
| DB03 | RolePermissions | 纳入 | 平台角色与权限关联 |
| DB04 | Drivers | 纳入 | 司机资料与资格状态；一用户至多一份当前司机档案 |
| DB04 | DriverCertificates | 纳入 | 司机资质证件；证件当前版本和审核状态分离 |
| DB04 | DriverAuditRecords | 纳入 | 司机档案审核历史，只追加 |
| DB04 | DriverCertificateAuditRecords | 纳入 | 司机证件审核历史，只追加 |
| DB05 | Vehicles | 纳入（基础） | 仅个人车辆资料；不建设车队、调度、企业车主 |
| DB05 | VehicleCertificates | 纳入 | 车辆基础证件及审核 |
| DB05 | VehicleCertificateAuditRecords | 纳入 | 车辆证件审核历史 |
| DB05 | DriverVehicles | 纳入（基础） | 记录司机使用/获授权车辆关系；不扩展为车队管理 |
| DB06 | Freights | 纳入 | 货源发布、审核、公开展示、到期和成交状态 |
| DB06 | FreightTargets | 纳入 | 仅支持公开或指定司机，不支持企业目标 |
| DB06 | FreightAttachments | 纳入 | 货源附件通过 FileRecords 管理 |
| DB06 | FreightAuditRecords | 纳入 | 货源审核历史，只追加 |
| DB07 | Quotations | 纳入 | 司机报价、议价、撤回、接受和失效 |
| DB07 | QuotationRecords | 纳入 | 报价变化历史，只追加 |
| DB07 | QuotationAttachments | 纳入（可选附件） | 仅存业务附件关联，不承担车辆/运力档案管理 |
| DB08 | Orders | 纳入 | 记录货主与司机直接达成的成交，不代表平台承运 |
| DB08 | OrderSnapshots | 纳入 | 固化成交时双方、货源、报价等必要交易事实；完整字段待恢复 |
| DB08 | OrderStatusRecords | 纳入 | 只记录双方约定的基本订单状态变化 |
| DB08 | OrderCancellationRecords | 纳入 | 保留取消申请/协商历史；不等于平台统一仲裁或理赔 |
| DB09 | Transports | 纳入（轻量） | 一订单至多一条过程记录；不承担调度和运输资源编排 |
| DB09 | TransportDriverRecords | 纳入（轻量） | 仅记录实际参与司机变更事实；不得发展成司机排班 |
| DB10 | TransportVehicleRecords | 纳入（轻量） | 仅记录实际使用车辆变更事实；不得发展成车队调度 |
| DB10 | TransportNodeRecords | 纳入（轻量） | 仅记录少量关键节点；不要求完整 TMS 节点编排 |
| DB10 | TransportNodeAttachments | 纳入（可选附件） | 节点凭证/照片关联 |
| DB10 | TransportLocationRecords | 可选/可暂缓 | GPS 非核心撮合能力；默认不持续采集，不作为成交或签收前置条件 |
| DB11 | ReceiptRecords | 纳入（轻量） | 记录签收结果、双方确认和版本历史 |
| DB11 | ReceiptAttachments | 纳入（可选附件） | 签收凭证附件 |
| DB11 | TransportExceptions | 纳入（轻量） | 仅异常上报、沟通和处理状态；不做责任认定/保险理赔 |
| DB11 | TransportExceptionRecords | 纳入（轻量） | 异常协商过程留痕 |
| DB11 | TransportExceptionAttachments | 纳入（可选附件） | 异常证据文件关联 |
| DB12 | Notifications | 纳入 | 撮合、报价、成交、订单和异常通知 |
| DB12 | UserNotifications | 纳入 | 每用户收件状态独立 |
| DB12 | NotificationTemplates | 纳入 | 模板版本与渲染快照 |
| DB12 | NotificationDeliveryRecords | 纳入 | 外部渠道投递任务聚合和重试；不宣称数据库逐次尝试审计 |
| DB12 | UserNotificationSettings | 纳入 | 用户通知偏好；重要安全/交易通知不可被全部关闭 |
| DB13 | SystemConfigurations | 纳入 | 仅全局、个人用户作用域；企业作用域暂缓 |
| DB13 | FileRecords | 纳入 | 文件元数据、扫描状态、授权下载和生命周期 |
| DB13 | OperationAuditRecords | 纳入 | 关键管理及业务敏感操作审计 |
| DB13 | LoginAuditRecords | 纳入 | 登录安全审计，不记录凭据原文 |
| DB13 | DictionaryTypes | 纳入 | 可配置业务字典类型；核心状态枚举仍由代码管理 |
| DB13 | DictionaryItems | 纳入 | 字典项及同类型父子关系 |
| DB13 | AdministrativeRegions | 纳入（基础） | 支撑货源起讫地选择；订单快照不得随区划更新 |
| DB13 | BackgroundJobs | 纳入（必要任务） | 仅承载过期、清理、通知等受控任务，不建设通用工作流 |
| DB13 | BackgroundJobExecutionRecords | 纳入（必要任务） | 任务执行结果与故障追踪 |
| DB13 | OutboxMessages | 纳入 | 业务事务内事件可靠发布；不引入独立消息代理作为首期前提 |

## 3. DB09–DB11 重点字段范围复核

### 3.1 Transports

**保留必要字段职责：**
- 运输记录主键、业务编号、OrderId、轻量运输状态。
- 实际司机/车辆当前关联（若双方需要在成交后确认或变更）。
- 少量关键时间点可作为快速读取投影，但必须定义唯一事实来源。
- CreatedAt、UpdatedAt、RowVersion 等必要技术字段。

**需要修正或降级：**
- `PlannedLoadingAt`、`EstimatedArrivalAt`：只有在货主/司机确实需要预约或展示预计时间时才保留；不得引入排程引擎。
- `ActualLoadingAt`、`DepartedAt`、`ActualArrivalAt`、`StartedAt`、`CompletedAt`：与 TransportNodeRecords 可能重复。建议节点记录作为事实来源，主表时间字段仅作为可选查询投影，并由同一事务维护；否则删除重复字段候选。
- `LastLatitude`、`LastLongitude`、`LastLocationAt`：仅 GPS 功能启用时才有意义；GPS 暂缓时不得作为主表必填或核心状态条件。
- 不加入调度员、路线、运力池、车辆排班、成本、承运结算等字段。

### 3.2 TransportDriverRecords / TransportVehicleRecords

保留目的仅为成交后实际参与人/车辆的可追溯记录。需进一步确认：
- 是否允许司机或车辆在运输过程中变更；若不允许，历史表可简化。
- 若保留变更历史，当前关系唯一、历史时间区间、主表投影必须一致。
- `ChangeReason` 属可选说明，不代表调度业务。
- 不增加班次、排班、车队、运力分配、车辆调度优先级等字段。
- 实际司机资格和车辆使用授权应在成交/开始运输时校验；平台不对运输履约承担承运责任。

### 3.3 TransportNodeRecords / TransportNodeAttachments

- 节点仅保留双方协同所需的少量里程碑，例如：已接单/待装货、装货完成、已发车、已到达、签收完成。精确枚举应与订单状态机统一，避免 10 个过细节点成为强制流程。
- 节点记录应有发生时间、平台接收时间、操作者、必要说明；坐标为可选，不要求每个节点定位。
- 更正/作废应保留原事实和更正关联；不得静默覆盖。
- `AttachmentCount` 为可由关联表统计的冗余字段，当前建议从正式字段字典中移除，除非有明确性能依据。
- 附件只保存 FileId 关联，下载时重新检查订单/运输权限。

### 3.4 TransportLocationRecords（可选 GPS）

默认建议：V1.0 首发不启用持续 GPS；如确有业务需求，再以单独变更启用低频位置点。

若启用，最小化建议字段职责：
- TransportId、DriverId、必要时 VehicleId。
- Latitude、Longitude、Accuracy。
- GpsOccurredAt、ReceivedAt。
- LocationSource、UploadStatus（如确有补传/异常隔离需求）。

默认建议暂缓或删除候选：
- `Altitude`、`Speed`、`Direction`：不服务核心撮合闭环，除非有明确用户场景。
- `DeviceIdentifier`：设备标识有额外隐私风险，默认不收集。
- `ConsentVersion`：单独保存文本版本不能证明有效授权事实；若 GPS 上线，必须有可审计授权事实（授权人、对象、目的、范围、版本、授权时间、撤回时间/事件），否则不得采集。
- GPS 保留期限、访问权限、采样频率和用户撤回流程必须在启用前确定。
- GPS 不能成为报价、成交、签收或订单完成的强制前置条件。

### 3.5 DB11 签收与异常

- `ReceiptRecords` 保留结果、状态、当前版本、提交/确认主体与时间、必要签收说明及凭证关联。
- `ExpectedPackageCount`、`ActualReceivedCount`、`DamagedCount`、`MissingCount`、`RejectedCount` 的统计口径必须先明确，破损/缺失/拒收可能重叠，不能直接求和。
- `Latitude/Longitude` 仅为可选签收地点信息；不应强制定位。
- `TransportExceptions` 只支持上报、协商、结果确认和关闭；不得加入责任比例、赔付金额、保险理赔状态、法律责任认定等复杂理赔字段。
- `IsOrderBlocked` 若保留，必须由受控规则/权限设置并审计，不能由任意上报者直接设置。
- 附件归属须确保异常处理记录属于同一异常，文件下载重新授权。

## 4. 其他模块跨范围复核问题

### DB01–DB03
- DB01 个人注册、身份、会话不可依赖 OrganizationId。
- DB02 两表暂缓。
- DB03 只保留平台后台 RBAC；`UserRoles` 中任何组织作用域字段/索引均从 V1.0 模型移除。司机、货主是业务身份，不建立强制 DRIVER/CUSTOMER 角色。

### DB04–DB05
- 司机档案审核是司机参与撮合的资格控制，不是平台雇佣/管理司机。
- 车辆信息只用于资料展示、资格核验及司机使用授权，不建设车队资产、调度、维护、油耗或成本模块。
- `Vehicles.OwnerOrganizationId` 及企业所有者二选一 CHECK 从 V1.0 模型移除；`OwnerUserId` 为当前个人所有者。
- DriverVehicles 的授权有效期约束是合法使用校验，不应扩展成排班表。

### DB06–DB08
- 货源发布、检索、报价、议价和成交是核心。
- FreightTargets 只允许公开或指定司机；公开货源不得生成目标行。
- 报价与订单记录双方成交事实；不得将平台设置为承运方、收款方或结算方。
- OrderSnapshot 应固化交易时双方约定信息，但不得复制无必要的敏感明文；敏感字段按字段级权限保护。
- 取消记录只留存双方申请/确认及状态，不扩展成平台理赔/仲裁系统。

### DB12
- 通知仅服务平台功能和双方协同；通知内容不得泄露未授权联系方式、精确地址或证件信息。
- 外部短信/邮件等渠道属于投递方式，不等于平台资金或运输服务。

### DB13
- `SystemConfigurations.ScopeType` V1.0 仅全局/个人用户两类，必须统一编码并提供旧编码迁移映射。
- FileRecords 必须有业务引用检查和下载时授权；不建设完整数字资产管理平台。
- 审计保留平台安全和关键交易操作，不采集无关用户行为。
- AdministrativeRegions 仅作为起讫地基础数据；不做 GIS 路线规划。
- BackgroundJobs 只承载必要后台任务；Outbox 只保障本地业务事务与事件可靠性，不要求首期部署消息中间件。

## 5. 发现的 OpenSpec 文档冲突（必须修正）

1. `design.md` 仍包含“企业角色授权必须校验组织成员状态”“Vehicles.OwnerUserId 与 OwnerOrganizationId 恰好一个非空”“FreightTargets 司机/企业目标二选一”等 V1.0 已暂缓设计，须改为历史说明或删除当前约束。
2. `database-field-dictionary.md` 的 DB04–DB06 概述仍残留企业所有者、企业货源目标的旧描述，须用个人用户范围决策覆盖。
3. `tasks.md` 仍存在“完成 FreightTargets、Vehicles 所有者二选一 CHECK”的未完成任务，该任务不应继续作为 V1.0 任务；应改为个人模式约束核验。
4. `design.md` 将 TransportNodeRecords 定义为 10 种细粒度节点，同时 Transports 又保存多组相同时间字段，存在事实重复和流程过度复杂风险。
5. `Transports.LastLatitude/LastLongitude/LastLocationAt` 与可选 GPS 表职责重叠，必须确定 GPS 未启用时的字段处置。
6. `TransportNodeRecords.AttachmentCount` 是冗余计数，未有性能证据，不建议纳入正式字典。
7. `TransportLocationRecords.ConsentVersion` 单字段不能证明授权事实；GPS 默认暂缓，启用前必须补齐授权证明模型和隐私规则。
8. DB11 签收数量字段缺乏互斥/重叠定义；订单完成条件必须依赖明确签收结果与异常状态，而非简单数量求和。
9. `ReceiptRecords` 与 `TransportExceptions` 必须通过复合关系或服务层事务保证 OrderId、TransportId、ReceiptId 的归属一致，单列外键不足。
10. `SystemConfigurations` 作用域编码存在 1/2/3 旧定义与 1/2 新定义冲突；必须先确认无现存数据后再迁移，不能静默重编号。

## 6. P0/P1/P2 修订清单

### P0：进入 DDL 前必须完成
- 清理 design.md 和字段字典中 V1.0 企业授权、企业车辆所有者、企业货源目标的有效设计残留。
- 确定 TransportNodeRecords 与 Transports 时间字段的唯一事实来源。
- 明确 GPS 首发是否暂缓；如启用，补齐授权事实和采集/撤回/访问/保留规则。
- 定稿 ReceiptRecords 数量口径和订单完成条件。
- 定稿订单、运输、签收、异常之间的复合归属约束。
- 恢复 DB01–DB08 原始字段证据，禁止以摘要代替字段字典。

### P1：实现前应完成
- 精简运输节点枚举，避免强制完整 TMS 流程。
- 评估移除 AttachmentCount 及无业务必要的 GPS 扩展字段。
- 明确司机/车辆变更是否属于 V1.0 必须能力。
- 明确配置作用域编码迁移方案。
- 明确各历史表和审计数据保留期限。

### P2：可后续优化
- GPS 低频位置点（独立启用变更）。
- 更丰富的运输节点展示、地图可视化。
- 高级后台任务调度、消息渠道扩展。

## 7. 本轮结论与下一步

- 本轮完成 54 张历史逻辑表逐表范围分类，并重点审查 DB09–DB11 的轻量化边界。
- 其中 DB02 两张暂缓；TransportLocationRecords 可选/可暂缓；其他表按上表范围实施或轻量实施。
- 本轮不是 52 张表的完整字段级审计。DB01–DB08 的原始字段缺口依旧存在，DB09–DB13 仍需字段类型、NULL、默认值、约束和索引逐列定稿。
- 下一步按模块开展字段级审查：先恢复 DB01–DB08 原始字段资料；在没有原始资料的情况下，只能整理缺口和逻辑建议，不能宣称字段定稿。
