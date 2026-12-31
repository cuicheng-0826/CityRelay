## ADDED Requirements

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
