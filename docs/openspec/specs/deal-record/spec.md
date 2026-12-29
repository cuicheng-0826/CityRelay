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
