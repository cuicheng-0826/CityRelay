# 撮合成交记录规格

## Purpose

本模块负责记录货主接受司机报价后形成的撮合成交结果。FreightDeals 是撮合成交记录，不是运输订单，只记录货主和司机达成交易撮合的事实；一期不通过该模块管理运输过程。

涉及数据库表：DB08.FreightDeals、DB08.FreightDealRecords。

## Requirements

### Requirement: REQ-DEAL-001 成交触发

成交记录 MUST 只能在货主接受有效报价时创建。操作人 MUST 是对应货源的发布人。

#### Scenario: 货主接受报价生成成交

- **GIVEN** 货主发布的货源存在一条有效报价
- **WHEN** 该货主接受该报价
- **THEN** 系统创建对应的 FreightDeals 记录
- **AND** 记录操作人为该货主

#### Scenario: 非发布人接受被拒绝

- **GIVEN** 用户不是该货源的发布人
- **WHEN** 该用户尝试接受报价
- **THEN** 系统拒绝操作
- **AND** 不创建成交记录

### Requirement: REQ-DEAL-002 成交唯一性

一条货源 MUST 最多生成一条成交记录，一份报价 MUST 最多生成一条成交记录。唯一约束为 UNIQUE(FreightId) 与 UNIQUE(QuotationId)。

#### Scenario: 同一货源重复成交被拦截

- **GIVEN** 某货源已经生成成交记录
- **WHEN** 再次对该货源发起成交
- **THEN** 系统拒绝创建
- **AND** 保持 UNIQUE(FreightId) 约束生效

#### Scenario: 同一报价重复成交被拦截

- **GIVEN** 某报价已经生成成交记录
- **WHEN** 再次引用该报价创建成交
- **THEN** 系统拒绝创建
- **AND** 保持 UNIQUE(QuotationId) 约束生效

### Requirement: REQ-DEAL-003 成交主体

FreightDeals MUST 保存 DealNo、FreightId、QuotationId、PublisherUserId、DriverId、VehicleId、FreightVersion、DealAmount、CurrencyCode、DealStatus、DealRemark、AcceptedAt、CreatedAt、UpdatedAt、RowVersion。

#### Scenario: 创建成交记录

- **WHEN** 系统在成交事务中创建 FreightDeals
- **THEN** 系统写入成交主体字段与快照字段
- **AND** 生成唯一 DealNo 与接受时间

### Requirement: REQ-DEAL-004 成交金额

成交金额 MUST 等于最终报价金额。成交币种 MUST 与货源币种和报价币种一致。

#### Scenario: 金额取最终报价

- **GIVEN** 报价经过议价后最终金额为 1200.00
- **WHEN** 货主接受该报价
- **THEN** 成交金额为 1200.00
- **AND** 与最终报价金额完全一致

#### Scenario: 币种不一致被拒绝

- **GIVEN** 报价币种与货源币种不一致
- **WHEN** 发起成交
- **THEN** 系统拒绝成交
- **AND** 不写入不一致币种的成交记录

### Requirement: REQ-DEAL-005 快照要求

成交记录 MUST 保存足以还原撮合条件的业务快照，包括货源标题、货物名称、货物描述、重量及单位、体积及单位、数量及单位、起点省市区、终点省市区、加密后的详细地址、装货时间要求、车型要求、车辆车牌快照。

快照用于保留成交时的业务事实，后续货源与车辆资料变化 MUST NOT 覆盖成交快照。

#### Scenario: 快照在成交时固化

- **WHEN** 成交记录被创建
- **THEN** 系统按成交时刻的货源与车辆信息写入快照字段
- **AND** 详细地址以密文形式保存

#### Scenario: 后续修改不覆盖快照

- **GIVEN** 成交记录已保存货源与车辆快照
- **WHEN** 货源信息或车辆资料被修改
- **THEN** 成交快照保持成交时刻的值
- **AND** 不被后续资料变更覆盖

### Requirement: REQ-DEAL-006 状态定义

DealStatus MUST 取以下四值：1 成交有效、2 解除处理中、3 已解除、4 已取消。这些状态 MUST 仅表达撮合关系的业务状态，MUST NOT 表达运输履约进度。

#### Scenario: 成交初始状态

- **WHEN** 成交记录被创建
- **THEN** DealStatus 为成交有效
- **AND** 不包含任何运输履约相关状态

### Requirement: REQ-DEAL-007 解除申请

成交有效状态下，符合规则的用户可以申请解除。申请信息 MUST 包括 CloseRequestedByUserId、CloseRequestedAt、CloseRequestReason。

#### Scenario: 提交解除申请

- **GIVEN** 成交记录处于成交有效状态
- **WHEN** 符合规则的用户申请解除并填写原因
- **THEN** 系统记录申请人、申请时间与申请原因
- **AND** 成交进入解除处理中状态

#### Scenario: 无资格用户申请被拒绝

- **GIVEN** 用户不符合解除规则
- **WHEN** 该用户申请解除
- **THEN** 系统拒绝申请
- **AND** 成交状态保持成交有效

### Requirement: REQ-DEAL-008 解除审核

解除申请进入处理中状态后，解除完成时 MUST 更新 DealStatus 为已解除，记录关闭操作人、关闭时间与关闭原因，并新增成交历史。

#### Scenario: 解除通过

- **GIVEN** 成交处于解除处理中状态
- **WHEN** 审核通过解除申请
- **THEN** DealStatus 更新为已解除
- **AND** 记录关闭操作人、关闭时间与关闭原因
- **AND** 新增成交历史记录

### Requirement: REQ-DEAL-009 解除申请拒绝

解除申请被拒绝时，DealStatus MUST 恢复成交有效，MUST 清空当前解除申请字段，并通过 FreightDealRecords 保存相关历史。历史申请记录 MUST NOT 被删除。

#### Scenario: 解除被拒绝

- **GIVEN** 成交处于解除处理中状态
- **WHEN** 审核拒绝解除申请
- **THEN** DealStatus 恢复为成交有效
- **AND** 当前解除申请字段被清空
- **AND** FreightDealRecords 保留本次申请与拒绝的历史

### Requirement: REQ-DEAL-010 取消

成交取消时 MUST 更新成交状态并记录历史。取消 MUST NOT 物理删除成交记录。

#### Scenario: 取消成交

- **WHEN** 成交被取消
- **THEN** 系统更新 DealStatus 为已取消
- **AND** 新增成交历史记录
- **AND** 成交记录本身仍存在

### Requirement: REQ-DEAL-011 不自动重新开放货源

成交解除或取消后，系统 MUST NOT 自动将货源恢复为招募中。是否重新开放货源 MUST 遵守独立的货源业务规则。

#### Scenario: 解除后货源状态不变

- **GIVEN** 某货源已生成成交记录
- **WHEN** 该成交被解除或取消
- **THEN** 货源不自动恢复为招募中
- **AND** 货源状态仅按独立货源规则变更

### Requirement: REQ-DEAL-012 历史记录

FreightDealRecords MUST 只新增，不覆盖历史，并使用 SequenceNumber，唯一维度为 DealId + SequenceNumber。序号 MUST 采用并发安全的生成方式。

历史记录 MUST 能够说明操作类型、前后状态、操作人、操作时间与操作原因，具体字段以 R3.1 SQL 结构为准。

#### Scenario: 追加成交历史

- **WHEN** 成交发生状态变更
- **THEN** 系统新增一条 FreightDealRecords 记录
- **AND** SequenceNumber 在同一 DealId 下唯一且连续

#### Scenario: 并发追加历史

- **GIVEN** 同一成交存在并发状态变更
- **WHEN** 多个事务同时追加历史
- **THEN** 系统分配的 SequenceNumber 不重复
- **AND** 唯一约束拦截冲突

### Requirement: REQ-DEAL-013 原子性

接受报价和创建成交 MUST 在同一数据库事务中完成，事务至少包括：锁定相关货源和报价数据、验证当前货主身份、验证货源状态、验证报价状态、验证货源版本、验证司机和车辆资格、验证车辆授权、验证报价金额和币种、更新报价为接受状态、新增报价接受历史、创建 FreightDeals、将最终报价状态更新为已成交、失效其他未完成报价、更新货源为成交状态、写入必要的成交历史和审计记录。

全部操作成功后才能提交事务，任何关键步骤失败都必须整体回滚。

#### Scenario: 接受报价的事务闭环

- **GIVEN** 货主接受一条有效报价
- **WHEN** 系统执行成交流程
- **THEN** 报价状态更新、报价历史新增、成交创建、其他报价失效与货源状态更新在同一事务内提交
- **AND** 任一校验失败时整体回滚，不留部分结果

### Requirement: REQ-DEAL-101 成交创建与报价推进

货主接受报价时，系统 MUST 在同一数据库事务内完成：更新报价为已接受并写入报价历史、创建 `FreightDeals` 记录、写入成交历史首条记录、将报价状态推进为已成交（7）并写入系统成交历史、失效同货源其他未完成报价并逐条写入报价历史、将货源状态更新为已成交（7）。报价状态 MUST NOT 停留在已接受（3）。

#### Scenario: 接受报价的完整闭环

- **GIVEN** 货源处于招募中且存在一条有效报价
- **WHEN** 货源发布人接受该报价
- **THEN** 系统创建一条 `FreightDeals` 记录且 `DealStatus` 为成交有效（1）
- **AND** 该报价状态为已成交（7）且不占用待处理名额
- **AND** 该报价历史新增一条系统成交记录，报价历史序号连续
- **AND** 成交历史新增序号为 1 的成交创建记录
- **AND** 货源状态更新为已成交（7）

#### Scenario: 其他未完成报价被失效

- **GIVEN** 同一货源存在两条有效报价
- **WHEN** 货源发布人接受其中一条
- **THEN** 另一条报价状态更新为已失效（6）且不占用待处理名额
- **AND** 该报价历史新增一条系统失效记录
- **AND** 失效动作与成交创建在同一事务内

#### Scenario: 任一校验失败整体回滚

- **GIVEN** 接受报价事务中的任一校验不通过
- **WHEN** 系统执行接受流程
- **THEN** 事务整体回滚
- **AND** 不留下成交记录、报价状态变化或货源状态变化

### Requirement: REQ-DEAL-102 成交快照固化

创建成交记录时，系统 MUST 以成交时刻数据库中的货源行与车辆行写入快照字段；详细地址密文 MUST 为按值复制的副本，对应源记录后续变更 MUST NOT 影响已保存快照。

#### Scenario: 快照取成交时刻值

- **GIVEN** 货源与车辆均已维护完整资料
- **WHEN** 接受报价创建成交记录
- **THEN** 成交记录保存货源标题、货物名称与描述、重量/体积/数量及单位、起终点省市区、起终点地址密文副本、装货时间要求、车型要求
- **AND** 保存车辆车牌、车型、车长与载重快照

#### Scenario: 货源修改不覆盖已保存快照

- **GIVEN** 已生成成交记录并保存快照
- **WHEN** 货源资料被修改
- **THEN** 成交记录的快照字段保持成交时刻的值

### Requirement: REQ-DEAL-103 成交编号与唯一性

成交编号 `DealNo` MUST 唯一。同一货源 MUST 最多生成一条成交记录，同一报价 MUST 最多生成一条成交记录。唯一约束冲突时系统 MUST 转换为可读业务错误并保持事务回滚。

#### Scenario: 重复成交被拒绝

- **GIVEN** 某货源已生成成交记录
- **WHEN** 再次尝试对该货源或该已成交报价创建成交
- **THEN** 系统拒绝操作并返回可读业务错误
- **AND** 不产生第二条成交记录

### Requirement: REQ-DEAL-104 解除申请

成交有效（1）状态下，货源发布人或成交司机任一方 MUST 可以申请解除；其他用户 MUST 被拒绝。申请原因 MUST 必填（去空白后 1—500 字符），备注可选（≤500 字符）。申请成功后系统 MUST 记录申请人、申请时间与申请原因，将成交状态更新为解除处理中（2），并写入一条动作类型为申请解除（2）的成交历史。

#### Scenario: 货主申请解除

- **GIVEN** 成交处于成交有效（1）
- **WHEN** 货源发布人填写原因申请解除
- **THEN** 系统记录 `CloseRequestedByUserId`、`CloseRequestedAt`、`CloseRequestReason`
- **AND** 成交状态更新为解除处理中（2）
- **AND** 成交历史新增 `ActionType=2`、`PreviousDealStatus=1`、`CurrentDealStatus=2`、`OperatorType=2 货主` 的记录

#### Scenario: 司机申请解除

- **GIVEN** 成交处于成交有效（1）
- **WHEN** 成交司机填写原因申请解除
- **THEN** 成交状态更新为解除处理中（2）
- **AND** 成交历史新增 `ActionType=2`、`OperatorType=1 司机` 且 `OperatorUserId` 为司机用户 ID 的记录

#### Scenario: 非当事人申请被拒绝

- **GIVEN** 用户既不是货源发布人也不是成交司机
- **WHEN** 该用户申请解除
- **THEN** 系统拒绝操作
- **AND** 成交状态保持成交有效（1）

#### Scenario: 缺少解除原因被拒绝

- **GIVEN** 成交处于成交有效（1）
- **WHEN** 当事人未填写原因或原因仅含空白申请解除
- **THEN** 系统拒绝操作
- **AND** 成交状态保持成交有效（1）

#### Scenario: 非成交有效状态申请被拒绝

- **GIVEN** 成交处于解除处理中（2）或终态（3、4）
- **WHEN** 当事人申请解除
- **THEN** 系统拒绝操作

### Requirement: REQ-DEAL-105 确认解除

解除处理中（2）状态下，平台后台管理员 MUST 可以确认解除。确认原因 MUST 必填（1—500 字符），备注可选。确认后系统 MUST 将成交状态更新为已解除（3），记录关闭操作人、关闭时间与关闭原因，清空解除申请三字段，并写入动作类型为确认解除（3）的成交历史。

#### Scenario: 管理员确认解除

- **GIVEN** 成交处于解除处理中（2）
- **WHEN** 平台后台管理员填写原因确认解除
- **THEN** 成交状态更新为已解除（3）
- **AND** `ClosedAt`、`ClosedByUserId`、`CloseReason` 被写入
- **AND** `CloseRequestedByUserId`、`CloseRequestedAt`、`CloseRequestReason` 被清空
- **AND** 成交历史新增 `ActionType=3`、`PreviousDealStatus=2`、`CurrentDealStatus=3`、`OperatorType=4 平台后台管理员` 的记录

#### Scenario: 非解除处理中状态确认被拒绝

- **GIVEN** 成交状态不是解除处理中（2）
- **WHEN** 管理员尝试确认解除
- **THEN** 系统拒绝操作

### Requirement: REQ-DEAL-106 拒绝解除

解除处理中（2）状态下，平台后台管理员 MUST 可以拒绝解除。拒绝原因 MUST 必填，备注可选。拒绝后系统 MUST 将成交状态恢复为成交有效（1），清空当前解除申请三字段，保持关闭字段为空，保留本次申请与拒绝的历史记录（历史记录 MUST NOT 被删除），并写入动作类型为拒绝解除（4）的成交历史。

#### Scenario: 管理员拒绝解除

- **GIVEN** 成交处于解除处理中（2）
- **WHEN** 平台后台管理员填写原因拒绝解除
- **THEN** 成交状态恢复为成交有效（1）
- **AND** `CloseRequestedByUserId`、`CloseRequestedAt`、`CloseRequestReason` 被清空
- **AND** 成交历史保留申请与拒绝两条记录，拒绝记录 `ActionType=4`、`PreviousDealStatus=2`、`CurrentDealStatus=1`
- **AND** 成交历史记录总数不减少

### Requirement: REQ-DEAL-107 管理员取消

平台后台管理员 MUST 可以取消处于成交有效（1）或解除处理中（2）的成交。取消原因 MUST 必填，备注可选。取消后系统 MUST 将成交状态更新为已取消（4），记录关闭操作人、关闭时间与关闭原因，清空解除申请三字段，写入动作类型为管理员取消（5）的成交历史，且成交记录 MUST NOT 被物理删除。

#### Scenario: 取消成交有效状态的成交

- **GIVEN** 成交处于成交有效（1）
- **WHEN** 管理员填写原因取消成交
- **THEN** 成交状态更新为已取消（4）
- **AND** 成交历史新增 `ActionType=5`、`PreviousDealStatus=1`、`CurrentDealStatus=4`、`OperatorType=4 平台后台管理员` 的记录
- **AND** 成交记录仍然存在

#### Scenario: 取消解除处理中状态的成交

- **GIVEN** 成交处于解除处理中（2）
- **WHEN** 管理员填写原因取消成交
- **THEN** 成交状态更新为已取消（4）
- **AND** 解除申请三字段被清空
- **AND** 成交历史新增 `ActionType=5`、`PreviousDealStatus=2`、`CurrentDealStatus=4` 的记录

#### Scenario: 终态成交不可取消

- **GIVEN** 成交处于已解除（3）或已取消（4）
- **WHEN** 管理员尝试取消
- **THEN** 系统拒绝操作

### Requirement: REQ-DEAL-108 成交历史序号并发安全

成交历史 `SequenceNumber` MUST 在同一 `DealId` 下唯一且连续；分配序号前 MUST 在事务内对成交主记录行加更新锁（`UPDLOCK, ROWLOCK`）后读取最大序号加一，MUST NOT 使用无锁的 `MAX(SequenceNumber)+1`。成交历史 MUST 只新增，不覆盖或删除既有记录。

#### Scenario: 并发状态变更序号不重复

- **GIVEN** 同一成交存在并发状态变更请求
- **WHEN** 多个事务同时追加成交历史
- **THEN** 各历史记录序号互不重复且连续
- **AND** 唯一约束 `UQ_FreightDealRecords_Sequence` 不出现冲突

#### Scenario: 并发重复申请仅一次成功

- **GIVEN** 成交处于成交有效（1）
- **WHEN** 两个请求同时申请解除
- **THEN** 仅一个请求成功并写入一条申请历史
- **AND** 另一个请求因状态不再满足而被拒绝

### Requirement: REQ-DEAL-109 成交历史操作人类型

成交历史 `OperatorType` MUST 按以下映射写入：1 司机、2 货主、3 系统、4 平台后台管理员。成交创建记 2 货主；申请解除按申请人身份记 2 货主或 1 司机；确认解除、拒绝解除、管理员取消记 4 平台后台管理员。

#### Scenario: 成交创建历史操作人

- **WHEN** 系统创建成交记录并写入首条成交历史
- **THEN** 该历史的 `ActionType` 为 1、`OperatorType` 为 2 货主、`OperatorUserId` 为货源发布人用户 ID
- **AND** `PreviousDealStatus` 为空、`CurrentDealStatus` 为 1

### Requirement: REQ-DEAL-110 成交查询与可见性

系统 MUST 提供成交详情、按货源查询与成交历史查询。成交详情与成交历史 MUST 仅对货源发布人与成交司机可见；其他用户 MUST 被拒绝。按货源查询时，货源不存在 MUST 返回未找到，发布人返回该货源成交记录，司机仅返回本人成交记录，其他用户返回空集合。成交历史 MUST 按 `SequenceNumber` 升序返回。

#### Scenario: 当事人查看成交历史

- **GIVEN** 成交记录已存在且包含多条历史
- **WHEN** 货源发布人或成交司机查询成交历史
- **THEN** 系统按 `SequenceNumber` 升序返回全部历史记录

#### Scenario: 第三方查看成交详情被拒绝

- **GIVEN** 用户既不是货源发布人也不是成交司机
- **WHEN** 该用户查询成交详情或成交历史
- **THEN** 系统拒绝操作

### Requirement: REQ-DEAL-111 解除或取消后货源不自动重新开放

成交被确认解除（3）或取消（4）后，系统 MUST NOT 自动将货源恢复为招募中或其他状态；货源状态 MUST 保持为已成交（7），仅由独立货源规则变更。系统 MUST NOT 因此删除成交记录或清除其快照。

#### Scenario: 解除后货源状态不变

- **GIVEN** 某货源已生成成交记录且货源状态为已成交（7）
- **WHEN** 该成交被确认解除或被管理员取消
- **THEN** 货源状态保持已成交（7）
- **AND** 成交记录与其快照仍存在

### Requirement: REQ-DEAL-112 报价提交的货源行锁与二次校验

司机提交报价时，系统 MUST 在事务内先对目标货源行加更新锁并做二次校验（货源存在、仍为招募中、审核通过、未过期、业务版本与预校验一致），校验通过后才插入报价。并发接受报价完成货源改状态后，提交报价 MUST 被拒绝。

#### Scenario: 接受与提交并发时提交被拒绝

- **GIVEN** 货源正在被接受报价并转入已成交（7）
- **WHEN** 另一司机同时提交新报价
- **THEN** 提交在校验阶段被拒绝
- **AND** 不产生新的有效报价记录

#### Scenario: 版本已变化时提交被拒绝

- **GIVEN** 货源业务版本已发生递增
- **WHEN** 司机基于旧版本信息提交报价
- **THEN** 系统拒绝操作并提示重新报价

### Requirement: REQ-DEAL-113 后台订单（成交记录）列表查询

系统 MUST 提供 `GET /api/admin/deals` 后台订单列表接口，仅允许账户状态正常且持有 `DEAL_MANAGE` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = DEAL`、`ActionCode = ACCESS_DENIED`、`ResourceType = FREIGHT_DEAL`、`ActionResult = Failure`）。接口 MUST 支持分页、关键字搜索、成交状态筛选与白名单排序，非法参数 MUST 返回 400。一期「订单」即撮合成交记录（`FreightDeals`），仅表示撮合达成，不代表运输订单或运输履约。

#### Scenario: 管理员或审核员查询订单列表

- **GIVEN** 平台存在已创建的成交记录，调用者持有 `DEAL_MANAGE`
- **WHEN** 调用 `GET /api/admin/deals?pageNumber=1&pageSize=20`
- **THEN** 返回 200 与分页结果
- **AND** 列表项包含成交 ID、成交编号、货源 ID/编号/标题快照、货物名称快照、货主用户 ID 与昵称、司机档案 ID、司机用户 ID 与司机姓名、车辆 ID 与车牌/车型快照、成交金额与币种、成交状态、成交时间、关闭时间、创建时间与更新时间
- **AND** 未指定排序时默认按 `id desc` 排列

#### Scenario: 按关键字与成交状态筛选

- **GIVEN** 平台存在多条不同状态与金额的成交记录
- **WHEN** 以成交编号、货源编号、货源标题快照、货物名称快照、车牌号快照、货主昵称或司机姓名作为 `keyword` 查询
- **THEN** 仅返回匹配的成交记录
- **WHEN** 以 `dealStatus=3` 筛选
- **THEN** 仅返回已取消的成交记录

#### Scenario: 按金额排序与分页

- **GIVEN** 平台存在金额不同的成交记录
- **WHEN** 调用 `GET /api/admin/deals?sortBy=dealAmount&sortOrder=asc&pageNumber=2&pageSize=1`
- **THEN** 返回 200，`totalCount` 为全部成交数
- **AND** 结果按成交金额升序排列且仅返回第 2 页 1 条记录

#### Scenario: 无权限或非法参数

- **GIVEN** 调用者为普通用户（无 `DEAL_MANAGE`）
- **WHEN** 调用 `GET /api/admin/deals`
- **THEN** 返回 403「无权查询后台订单列表。」
- **AND** 写入一条失败审计记录
- **WHEN** 管理员传入不在白名单的 `sortBy`（白名单：`id`、`dealNo`、`dealAmount`、`dealStatus`、`acceptedAt`、`createdAt`、`updatedAt`）或非法 `dealStatus`
- **THEN** 返回 400 与明确错误信息

### Requirement: REQ-DEAL-014 成交解除人工审核开关

系统 MUST 通过系统配置 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 控制成交解除是否需人工审核。**默认关闭**（未配置、禁用或取值无法解析）：当事人申请解除时 MUST 在同一事务内直接置成交为已取消，关闭时间=当前时间、关闭人=申请人、关闭原因=申请原因，清空当前申请字段，并依次写入「申请解除」（操作人申请人）与「确认解除」（操作人类型系统、备注固定「无需人工审核，系统自动通过」）两条历史；审计 MUST 记录 `DEAL_CLOSE_REQUEST`（普通用户）与 `DEAL_CLOSE_CONFIRM`（系统）。开关显式开启时 MUST 保持既有流程：成交进入解除待确认，等待后台确认或拒绝。解除后货源状态规则不变。

#### Scenario: 默认关闭申请后自动确认解除

- **GIVEN** `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 配置不存在（默认关闭），成交处于生效中
- **WHEN** 货主或司机申请解除成交并填写原因
- **THEN** 成交直接变为已取消，关闭人、关闭时间、关闭原因按自动确认规则写入，当前申请字段为空
- **AND** 历史新增「申请解除」（申请人操作）与「确认解除」（系统操作、固定备注）两条记录
- **AND** 审计写入 `DEAL_CLOSE_REQUEST`（普通用户）与 `DEAL_CLOSE_CONFIRM`（系统）
- **AND** 货源保持已成交，不自动重新开放

#### Scenario: 开关开启保持人工审核流程

- **GIVEN** `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 值为 true 且启用
- **WHEN** 当事人申请解除成交
- **THEN** 成交进入解除待确认并记录申请人、申请时间与申请原因
- **AND** 仅新增一条「申请解除」历史与一条 `DEAL_CLOSE_REQUEST` 审计
- **AND** 后台具备 `DEAL_MANAGE` 权限的管理员可确认解除或拒绝解除

### Requirement: REQ-DEAL-015 成交解除审核开关查询与一键自动确认

后台 MUST 提供成交解除人工审核开关状态查询与一键自动确认能力，二者均要求操作人账户正常且持有 `DEAL_MANAGE` 权限，无权限 MUST 返回 403 并写入 `DEAL`/`ACCESS_DENIED`/`DEAL` 失败审计。开关关闭时 MUST 允许一键自动确认全部解除待确认成交（返回处理数量并写 `DEAL_CLOSE_AUTO_CONFIRM` 批量审计，逐条新增平台管理员「确认解除」历史并置为已取消）；开关开启时该操作 MUST 被拒绝且不改写任何成交。后台订单列表项 MUST 返回当前解除申请字段（申请人 ID、申请人昵称、申请时间、申请原因）。

#### Scenario: 查询开关状态与待审核数量

- **GIVEN** 管理员持有 `DEAL_MANAGE` 权限
- **WHEN** 调用 `GET /api/deals/close-review/toggle`
- **THEN** 返回 `manualAuditEnabled` 与当前解除待确认成交数量 `pendingCount`
- **WHEN** 普通用户调用同一接口
- **THEN** 返回 403「无权执行成交管理操作。」并写入失败审计

#### Scenario: 开关关闭一键自动确认存量待审核

- **GIVEN** 开关关闭且存在解除待确认成交
- **WHEN** 持有 `DEAL_MANAGE` 权限的管理员调用 `POST /api/deals/close-review/auto-confirm-pending`
- **THEN** 全部解除待确认成交变为已取消并新增平台管理员「确认解除」历史（备注固定文案）
- **AND** 其他状态成交保持原状态
- **AND** 返回 `{ confirmedCount }` 并写入 `DEAL_CLOSE_AUTO_CONFIRM` 审计
- **WHEN** 再次执行同一操作
- **THEN** 返回数量为 0

#### Scenario: 开关开启时一键操作被拒绝

- **GIVEN** 开关开启且存在解除待确认成交
- **WHEN** 持有 `DEAL_MANAGE` 权限的管理员调用一键自动确认接口
- **THEN** 返回 400「人工审核开关开启时不能批量自动通过。」且不改写任何成交

#### Scenario: 后台订单列表返回解除申请信息

- **GIVEN** 成交处于解除待确认且已填写申请信息
- **WHEN** 管理员查询后台订单列表
- **THEN** 列表项返回申请人 ID、申请人昵称、申请时间与申请原因
- **AND** 无解除申请的成交上述字段为空

## 验收标准

- 货主可以接受有效报价。
- 同一货源不能重复成交。
- 同一报价不能重复成交。
- 成交金额与最终报价一致。
- 成交快照完整。
- 成交记录不能被普通业务物理删除。
- 解除申请能够处理。
- 解除申请拒绝后状态正确恢复。
- 解除或取消不自动重新开放货源。
- 不存在运输履约字段或流程扩展。
