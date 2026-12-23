# DB09–DB13 P0 阻断项设计决策（第二阶段）

> 状态：设计层决策已收敛，仍需映射到完整字段字典、DDL 与集成测试。
> 本文件是 V1.0 当前有效设计决策；历史字段底稿仅用于差异比对。
> 本轮没有连接 SQL Server，也没有执行 DDL、EF Core Migration 或 OpenSpec CLI。

## 1. 决策总览

| 编号 | 阻断事项 | 当前决策 | 状态 |
|---|---|---|---|
| P0-01 | Transports 实际司机可空性 | `ActualDriverId NOT NULL`；运输记录在订单已选定司机后创建 | 已收敛 |
| P0-02 | 运输主表时间与节点事件重复 | `TransportNodeRecords` 是事件事实源；主表时间仅作投影 | 已收敛 |
| P0-03 | 签收数量口径 | 明确实收、破损、拒收、缺失的包含关系，不进行分类简单求和 | 已收敛 |
| P0-04 | 订单/运输/签收/异常跨表归属 | 优先采用复合候选键与复合外键，辅以同事务状态校验 | 设计已收敛 |
| P0-05 | 配置作用域旧编码迁移 | 旧 1→新 1；旧 3→新 2；旧 2 企业配置暂缓并隔离归档 | 已收敛，执行前需盘点 |
| P0-06 | FileRecords 存储容器 NULL 唯一语义 | `StorageContainer` 改为 NOT NULL，空字符串代表 Provider 默认容器 | 已收敛 |
| P0-07 | Outbox fencing token | 新增 `LockToken UNIQUEIDENTIFIER NULL`，每次领取重新生成 | 已收敛 |

## 2. P0-01：运输司机与车辆可空性

### 决策

1. 货源成交前必须已有明确承运司机：报价成交时选择具体司机；固定价直接接单时，接单司机就是承运司机。
2. 订单创建时承运司机已经确定；运输记录随订单创建或进入运输准备阶段时，`Transports.ActualDriverId` 必须非空。
3. `ActualDriverId` 表示当前被确认的承运司机，不表示平台代为雇佣或调度司机。
4. `ActualVehicleId` 允许在运输准备阶段为空。
5. 运输状态进入“运输中”之前，必须确定车辆，并校验：
   - 车辆审核通过且可用；
   - 车辆满足货源车辆要求；
   - 司机与车辆授权关系在业务生效时点有效；
   - 当前司机、车辆投影与各自历史表当前行一致。
6. 若未来发生司机或车辆更换，必须通过专用应用服务在同一事务内结束旧当前记录、创建新当前记录并更新 Transports 投影。不得直接改主表字段。

### 约束与测试

- `Transports.ActualDriverId NOT NULL`。
- `Transports.ActualVehicleId NULL`（准备阶段允许）。
- `TransportDriverRecords` 每个 Transport 最多一条 `IsCurrent=1`。
- `TransportVehicleRecords` 每个 Transport 最多一条 `IsCurrent=1`；运输开始前必须存在当前车辆。
- 集成测试覆盖成交建单、司机确认、车辆补录、车辆授权过期、并发更换和主表/历史表一致性。

## 3. P0-02：运输时间事实源与投影字段

### 决策

`TransportNodeRecords` 是运输事件的唯一事实来源。事件的发生时间、提交时间、操作者、来源和更正关系以节点记录为准。

`Transports` 中为列表筛选、订单详情快速展示保留的时间字段属于**派生投影字段**，不允许由普通业务接口独立写入。节点新增、更正或作废时，由同一应用服务事务更新对应投影。

| Transports 时间字段 | 定位 | 对应节点事实 |
|---|---|---|
| PlannedLoadingAt | 计划/约定时间，不是实际事件 | 不由节点反向生成 |
| EstimatedArrivalAt | 预计到达时间，不是实际事件 | 不由节点反向生成 |
| ActualLoadingAt | 投影 | 装货完成/装货确认节点 |
| DepartedAt | 投影 | 已发车/离开发货地节点 |
| ActualArrivalAt | 投影 | 到达目的地节点 |
| StartedAt | 投影 | 首个有效运输开始节点；若与 DepartedAt 同义，最终字段字典只保留一个 |
| CompletedAt | 投影 | 运输完成节点；订单完成仍由签收及异常规则决定 |

### 防止重复事实

- 不允许客户端同时提交节点事实和任意主表实际时间。
- 投影必须由节点事实重算或在同一事务内更新。
- 节点更正/作废后，相关投影必须按有效节点重新计算。
- 若 `StartedAt` 与 `DepartedAt` 在最终状态矩阵中完全同义，删除其中一个，不能保留两个可独立变化的时间。
- `CompletedAt` 只表示运输执行完成节点，不自动等于订单已完成。

## 4. P0-03：签收数量口径

### 决策

签收数量统一采用以下定义：

- `ExpectedPackageCount`：订单预期交付总件数。
- `ActualReceivedCount`：签收清点时实际到场/交付现场可核对的总件数，包含完好件、破损件以及现场拒收件。
- `DamagedCount`：`ActualReceivedCount` 的子集，表示到场件中存在破损的件数。
- `RejectedCount`：`ActualReceivedCount` 的子集，表示到场但被收货方拒绝接收的件数。
- `MissingCount`：预期件数中未到场的件数，清点完成时应满足 `MissingCount = ExpectedPackageCount - ActualReceivedCount`。

### 明确禁止

- 不得使用 `ActualReceivedCount + DamagedCount + RejectedCount + MissingCount = ExpectedPackageCount`，因为破损和拒收均是实到件的分类/子集。
- `DamagedCount` 与 `RejectedCount` 可能重叠（例如破损件被拒收），因此两者也不得直接相加。
- 未完成清点时，不得把未知数量伪装为 0；字段可空性应区分“未清点”和“确认数量为零”。

### 校验

清点完成时：
- 所有数量均非负；
- `ActualReceivedCount <= ExpectedPackageCount`；
- `MissingCount = ExpectedPackageCount - ActualReceivedCount`；
- `DamagedCount <= ActualReceivedCount`；
- `RejectedCount <= ActualReceivedCount`。

如业务需要表达“拒收但仍留在现场/已退回”等不同处置结果，应通过签收结果/备注或后续明确字段表达，不改变上述数量包含关系。

## 5. P0-04：跨表归属完整性

### 核心规则

同一业务链上的 OrderId、TransportId、ReceiptId、ExceptionId 必须指向同一订单/运输上下文，不能仅依赖前端传入 ID。

### 推荐复合候选键与外键

1. `Transports` 建立候选键 `(Id, OrderId)`。
2. `ReceiptRecords` 建立候选键 `(Id, OrderId, TransportId)`，并以 `(TransportId, OrderId)` 引用 `Transports(Id, OrderId)`。
3. `TransportExceptions` 的 `(TransportId, OrderId)` 引用 `Transports(Id, OrderId)`。
4. `TransportExceptions` 中非空 `ReceiptId` 应通过 `(ReceiptId, OrderId, TransportId)` 引用 `ReceiptRecords(Id, OrderId, TransportId)`。
5. `TransportExceptionRecords` 建立 `(Id, ExceptionId)` 候选键。
6. `TransportExceptionAttachments` 中非空 `ExceptionRecordId` 与 `ExceptionId` 通过复合外键保证属于同一异常。
7. 所有历史/附件外键默认 `ON DELETE NO ACTION`；跨状态合法性仍需应用服务在事务内校验。

### 实施注意

SQL Server 复合外键要求被引用列具有匹配的候选键/唯一约束。字段顺序、NULL 组合和过滤唯一索引须在 DDL 阶段逐项核对。不能只写“应用层保证”而不列出具体事务边界。

## 6. P0-05：SystemConfigurations 作用域迁移

### V1.0 新编码

- `ScopeType = 1`：全局；`ScopeId = 0`。
- `ScopeType = 2`：用户；`ScopeId = UserId`。
- 企业作用域不属于 V1.0 有效模型。

### 旧数据迁移映射

| 旧 ScopeType | 含义 | 新处理 |
|---|---|---|
| 1 | 全局 | 映射为 1，ScopeId 规范为 0 |
| 2 | 企业 | 不映射到个人用户；隔离归档，待未来企业版本评估 |
| 3 | 用户 | 映射为 2，ScopeId 保持对应 UserId |

### 上线前必须执行

- 统计旧 ScopeType 各编码数量、重复键、无效 ScopeId。
- 识别旧企业配置是否仍被代码、任务或配置读取逻辑引用。
- 生成可回滚的数据迁移脚本和迁移前后核对报表。
- 迁移后验证 `(ConfigKey, ScopeType, ScopeId)` 唯一。
- 迁移脚本不得将企业 ScopeId 直接解释为 UserId。
- 若当前部署不存在旧数据，仍需记录“盘点为零”的证据，不得省略迁移核验。

## 7. P0-06：FileRecords 存储容器唯一语义

### 决策

`StorageContainer` 在 V1.0 统一为 `NOT NULL`：

- 非空值：实际容器/Bucket 名称。
- 空字符串 `''`：该 StorageProvider 的默认容器。
- 唯一约束：`(StorageProvider, StorageContainer, StorageKey)`。

不再用 NULL 表达默认容器，避免 SQL Server 唯一索引对 NULL 的语义造成重复定位记录。

### 迁移与校验

- 历史 NULL 统一转换为空字符串。
- 同一 Provider 下先检查转换后是否出现重复 `(Provider, '', StorageKey)`。
- StorageKey 必须在对应 Provider/Container 命名空间内稳定且不可复用。
- 业务删除、解绑附件不等于物理删除文件；清理前检查有效业务引用。

## 8. P0-07：Outbox fencing token

### 决策

新增字段：

`LockToken UNIQUEIDENTIFIER NULL`

每次 Worker 成功领取事件时生成新的随机 LockToken，并与 `LockedBy`、`LockExpiresAt`、处理中状态在同一原子领取操作中写入。

### 状态更新条件

Worker 完成、失败、续租时，必须同时匹配：
- `EventId`；
- 当前 `LockedBy`；
- 当前 `LockToken`；
- 租约仍有效（续租/完成的具体边界按事务时间判定）。

旧 Worker 即使恢复运行，也因持有旧 LockToken 而无法覆盖新 Worker 的处理结果。

### 状态规则

- 未领取/待处理：`LockToken IS NULL`，无有效租约。
- 处理中：`LockToken IS NOT NULL`、`LockedBy IS NOT NULL`、`LockExpiresAt IS NOT NULL`。
- 租约过期：可被新 Worker 原子重新领取，并生成全新 LockToken。
- 完成/死信/回到待重试：清空锁定字段。
- 消费者仍须按 EventId 幂等；fencing token 不能替代业务消费幂等。

## 9. 本轮仍未解除的 DDL 门槛

以下事项仍须完成，不能因 P0 设计决策已写入文档就宣称数据库定稿：

1. DB01–DB08 完整逐字段字典仍缺原始字段资料，若无原稿须按模块逐项确认后建立正式字段版本。
2. DB09–DB13 每列 SQL 类型、长度、NULL、默认值、CHECK、索引仍需汇总到同一权威字段字典。
3. 需确认 `StartedAt` 与 `DepartedAt` 是否同义，并将节点类型/状态迁移矩阵固定。
4. 需完成 SystemConfigurations 旧数据盘点与可回滚迁移脚本。
5. 需完成所有复合候选键/复合外键的 SQL Server DDL 兼容性检查。
6. 需完成 Outbox 原子领取 SQL、租约续期和旧 Worker 失效测试。
7. 需补齐成交、运输开始、签收、异常归属、配置迁移、文件定位和 Outbox 并发的集成测试方案。
8. 尚未执行 OpenSpec CLI、SQL Server DDL、EF Core Migration 或数据库集成测试。

## 10. 下一阶段

建议下一步进入 **DB09–DB13 字段字典第二轮定稿**：把本文件的决策映射到逐表逐列矩阵，补齐数据类型、长度、可空、默认值、索引、CHECK、外键及删除行为；同时将仍需用户业务确认的字段单独列出，避免把设计假设冒充历史确认。
