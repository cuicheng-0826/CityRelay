# 报价与议价技术设计（DB07）

## 1. 设计约束

1. 模块化单体 + Clean Architecture 分层：依赖方向 `WebApi → Infrastructure → Application → Domain`。
2. 单一主 `CityRelayDbContext`，不引入第二数据源。
3. 不修改 R3.1 基线 SQL；枚举化后 EF 模型快照零变化。
4. 行为变更走 OpenSpec 变更流程，本变更是 DB07 的落地载体。
5. 未实际运行并检查结果，不得声称构建、测试、Migration 或 OpenSpec 校验成功。

## 2. 分层职责

| 层 | 文件 | 职责 |
| --- | --- | --- |
| Domain | `Rules/QuotationRules.cs` | 纯规则：状态流转合法性、金额与币种校验、状态与 `IsActive` 一致性、议价轮次语义 |
| Domain | `Enums/QuotationStatus.cs`、`Enums/QuotationActionType.cs` | 改为 `: byte` 底层 |
| Application | `Quotations/IQuotationManagementService.cs` | 报价业务契约 |
| Application | `Quotations/IQuotationRecordService.cs` | 报价历史查询契约 |
| Application | `Quotations/Models/QuotationModels.cs` | 请求与响应 DTO |
| Infrastructure | `Services/Quotations/QuotationManagementService.cs` | 报价业务实现 |
| Infrastructure | `Services/Quotations/QuotationRecordService.cs` | 报价历史查询实现 |
| Infrastructure | `Services/Quotations/QuotationRecordWriter.cs` | **共享历史写入器**：并发安全的序号分配与历史记录落库 |
| Infrastructure | `Persistence/Configurations/Quotations/*` | 移除枚举的 `HasConversion<byte>()` |
| WebApi | `Controllers/QuotationController.cs` | 报价接口 |

### 2.1 为什么抽出 `QuotationRecordWriter`

历史序号分配必须并发安全，且**货源侧的旧报价失效路径**与**报价侧的全部状态变更路径**都需要同一套逻辑。若各自实现 `MAX+1`，必然重现已存在的无锁缺陷。

`QuotationRecordWriter` 统一负责：
1. 在事务内锁定报价主记录（`UPDLOCK, ROWLOCK`）。
2. 读取该报价当前最大 `SequenceNumber` 并 +1。
3. 构造并写入 `QuotationRecord`。

调用方只需传入报价实体、动作类型、前后金额、前后状态、操作人与备注。

> 关键约束：`QuotationRecordWriter` **必须在事务内调用**，且事务隔离级别至少为 `ReadCommitted`（配合 `UPDLOCK` 行锁即可保证同报价的序号唯一）。写入方负责事务边界，避免出现「历史已写但主表状态未更新」的中间态。

## 3. 枚举化改造

`QuotationStatus` 与 `QuotationActionType` 由 `int` 底层改为 `: byte` 底层。

对应配置变更：

```csharp
// 变更前
builder.Property(x => x.QuotationStatus)
    .HasConversion<byte>()
    .IsRequired();

// 变更后
builder.Property(x => x.QuotationStatus)
    .IsRequired();
```

`QuotationRecord.PreviousStatus` / `CurrentStatus` 当前为 `byte?`，本变更**不改**这两个字段的类型 —— 它们在基线中是裸 `TINYINT`，没有对应的强类型枚举定义，且状态取值由 `QuotationStatus` 决定但基线未定义「历史记录状态字段是否应使用同一枚举」。保留 `byte?` 可避免扩大变更面。如需一并枚举化，另行提变更。

> `FreightDealStatus` 同属 DB08，本变更不处理。

**预期结果**：`dotnet ef migrations has-pending-model-changes` 无待变更，数据库列类型仍为 `TINYINT`，基线结构比对差异仍为 0。

## 4. 领域规则设计

### 4.1 状态流转规则

```csharp
public static bool CanTransit(
    QuotationStatus current,
    QuotationStatus target)
```

允许的流转：

| 动作 | 允许的源状态 | 目标状态 |
| --- | --- | --- |
| 司机修改报价金额 | 1 | 1 |
| 货主发起议价 | 1 | 2 |
| 司机提出新金额 | 2 | 2 |
| 司机接受货主议价金额 | 2 | 1 |
| 货主接受 | 1、2 | 3 |
| 货主拒绝 | 1、2 | 4 |
| 司机撤回 | 1、2 | 5 |
| 系统失效 | 1、2 | 6 |
| 系统成交 | 3 | 7 |

终态 4、5、6、7 不可作为源状态继续流转。

### 4.2 状态与 `IsActive` 一致性

```csharp
public static bool RequiresActiveFlag(QuotationStatus status)
```

- 状态 1、2 → `IsActive = true`
- 状态 3、4、5、6、7 → `IsActive = false`

服务层在每次状态变更后统一调用，确保与基线 CHECK 约束 `CK_Quotations_Active` 一致。

### 4.3 金额与币种校验

```csharp
public static void ValidateAmount(
    FreightPricingType pricingType,
    decimal? expectedPrice,
    decimal amount)
```

- 金额必须大于零。
- 定价模式为「固定价格（1）」时，金额必须等于 `ExpectedPrice`。
- 定价模式为「自由报价（2）」或「固定价格可议价（3）」时，金额只需大于零。

```csharp
public static void ValidateCurrency(string freightCurrencyCode, string quotationCurrencyCode)
```

报价币种必须与货源币种完全一致（大小写不敏感，比较前统一大写）。

### 4.4 议价轮次

`NegotiationRound` 在**双方各自提出新金额**时递增 1：

- 司机提出新金额（ActionType=4）→ +1
- 货主提出议价金额（ActionType=3）→ +1
- 司机接受货主议价金额（ActionType=10）→ **不递增**（不是提出新金额，是接受）
- 状态变更但金额不变的动作 → 不递增

同时更新 `LastNegotiatedAt` 为当前 UTC 时间。

## 5. 报价服务设计

### 5.1 提交报价

```
SubmitAsync(driverUserId, request)
  1. 校验请求参数（金额大于零等）
  2. 校验司机资格（复用 IDriverQualificationService）
  3. 加载货源：状态必须为招募中、审核通过、未过期
  4. 校验货源可见性：指定司机模式下必须在名单内
  5. 加载车辆：状态正常、审核通过
  6. 校验车辆归属与授权：本人车辆要求司机即车主；他人车辆要求存在有效授权
  7. 校验金额与币种（依货源定价模式）
  8. 生成唯一 QuotationNo
  9. 写入 Quotation（快照固化、IsActive=true、状态 1、FreightVersion 取货源当前版本）
 10. 写入 QuotationRecord（ActionType=1、PreviousAmount=null）
 11. 提交事务
```

事务：`Serializable`（过滤唯一索引的并发插入冲突需要串行化才能给出可读错误）。

**唯一约束冲突处理**：并发提交时 `UX_Quotations_Active_Freight_Driver` 会拦截重复。捕获 `DbUpdateException` 并检查内层 `SqlException` 编号 2601/2627，转换为可读的业务错误「该司机已对该货源存在有效报价」。

### 5.2 司机修改报价金额

```
ModifyAsync(driverUserId, quotationId, request)
  1. 加载报价，校验操作人是报价对应的司机
  2. 状态必须为 1
  3. 校验金额与币种
  4. 锁定报价主记录
  5. 更新 QuotationAmount、UpdatedAt
  6. 写入 QuotationRecord（ActionType=2、前后金额）
  7. 提交事务
```

### 5.3 货主发起议价

```
ProposeNegotiationAsync(shipperUserId, quotationId, request)
  1. 加载报价，校验操作人是货源发布人
  2. 状态必须为 1
  3. 校验议价金额（依定价模式）
  4. 锁定报价主记录
  5. 状态推进到 2；NegotiationRound+1；LastNegotiatedAt 更新
  6. 写入 QuotationRecord（ActionType=3、CurrentAmount=货主议价金额）
  7. 提交事务
```

按 proposal 第 6 节第 2 项的当前决策：**不改写 `QuotationAmount`**，货主议价金额只存在于历史记录中。

### 5.4 司机还价

```
CounterOfferAsync(driverUserId, quotationId, request)
  1. 加载报价，校验操作人是报价对应的司机
  2. 状态必须为 2
  3. 校验金额与币种
  4. 锁定报价主记录
  5. QuotationAmount = 新金额；NegotiationRound+1；LastNegotiatedAt 更新；状态保持 2
  6. 写入 QuotationRecord（ActionType=4、前后金额）
  7. 提交事务
```

### 5.5 司机接受货主议价金额

```
AcceptShipperProposalAsync(driverUserId, quotationId)
  1. 加载报价，校验操作人是报价对应的司机
  2. 状态必须为 2
  3. 读取最近一条 ActionType=3 的历史，取其 CurrentAmount 作为议价金额
  4. 锁定报价主记录
  5. QuotationAmount = 议价金额；状态回到 1；LastNegotiatedAt 更新
  6. 写入 QuotationRecord（ActionType=10、前后金额）
  7. 提交事务
```

若不存在货主议价记录，抛出「货主尚未提出议价金额」。

### 5.6 货主接受 / 拒绝

```
AcceptAsync(shipperUserId, quotationId)
RejectAsync(shipperUserId, quotationId, request)
```

接受时的完整校验（基线 spec REQ-QUOTATION-015）：

1. 操作人是货源发布人。
2. 货源处于允许成交的状态（招募中）。
3. 报价属于该货源。
4. 报价状态允许接受（1 或 2）。
5. 报价 `FreightVersion` 与货源当前版本一致 —— **不一致直接拒绝**。
6. 司机资格仍然满足（复用资格判定）。
7. 车辆状态与审核仍然有效。
8. 车辆授权仍然有效。
9. 报价金额大于零、币种与货源一致。

接受后：状态推进到 3、`IsActive=false`、`AcceptedAt` 置位、写入 ActionType=5 历史。

> 按 proposal 第 6 节第 6 项的当前决策：DB07 只推进到 3「已接受」。推进到 7「已成交」与 `FreightDeals` 创建属于 DB08 的同一事务。

拒绝时：状态推进到 4、`IsActive=false`、`RejectedAt` 置位、写入 ActionType=6 历史。

### 5.7 司机撤回

```
WithdrawAsync(driverUserId, quotationId)
```

状态必须为 1 或 2；推进到 5、`IsActive=false`、`WithdrawnAt` 置位、写入 ActionType=7 历史。

### 5.8 历史序号并发安全实现

核心代码形态：

```csharp
// 在事务内执行，锁定报价主记录行
var locked = await _dbContext.Quotations
    .FromSqlRaw(
        """
        SELECT * FROM dbo.Quotations WITH (UPDLOCK, ROWLOCK)
        WHERE Id = {quotationId}
        """)
    .SingleOrDefaultAsync(cancellationToken);

var nextSequence = await _dbContext.QuotationRecords
    .Where(x => x.QuotationId == quotationId)
    .Select(x => (int?)x.SequenceNumber)
    .MaxAsync(cancellationToken) ?? 0;
```

`UPDLOCK` 保证并发事务对同一报价行串行化，`ROWLOCK` 避免不必要的表级锁。读取最大序号时该报价行已被本事务持有排他锁，其他事务无法插入同一报价的历史记录，因此序号不重复；唯一约束 `UQ_QuotationRecords_Sequence` 作为最终兜底。

> `FromSqlRaw` 使用插值形式（`{quotationId}`）由 EF Core 参数化，不存在 SQL 注入风险。

### 5.9 货源侧旧报价失效的修正

`FreightManagementService.InvalidateActiveQuotationsAsync` 当前使用无锁 `MAX+1`，违反 REQ-QUOTATION-014。修正为调用 `QuotationRecordWriter`。

由于该方法运行在货源更新事务内，序号分配必须与货源版本递增在同一事务。修正方式：
- `FreightManagementService` 注入 `QuotationRecordWriter`。
- 失效循环中改为调用写入器分配序号。

> 依赖方向检查：`QuotationRecordWriter` 位于 Infrastructure 层，`FreightManagementService` 同层，依赖 Infrastructure 内部类不违反 Clean Architecture 分层规则（同层内协作）。

## 6. 并发控制约定

| 操作 | 隔离级别 | 锁方式 | 乐观并发 |
| --- | --- | --- | --- |
| 提交报价 | Serializable | 过滤唯一索引天然约束 | 不适用 |
| 报价状态变更 | ReadCommitted | `UPDLOCK, ROWLOCK` 锁报价行 | 不使用（行锁已串行化） |
| 货源版本递增 | Serializable | — | `ExecuteUpdate` + `RowVersion` 谓词 |
| 货源旧报价失效 | 随货源事务 | `UPDLOCK, ROWLOCK` | — |

**不使用 `RowVersion` 乐观并发做报价状态变更**：`Quotations.RowVersion` 存在，但报价状态流转涉及多方协作（司机与货主交替操作），使用行锁 + 状态前置校验比乐观并发更贴合语义，且可避免「陈旧令牌导致合法操作被拒」的问题。

## 7. 测试架构

### 7.1 单元测试（`CityRelay.UnitTests/Quotations/QuotationRulesTests.cs`）

覆盖纯规则：
- 状态流转允许与拒绝的各种组合。
- `RequiresActiveFlag` 对 7 个状态的取值。
- 金额校验：固定价格必须相等、自由报价可自定、固定可议价可不同、零与负数被拒。
- 币种一致性。
- 议价轮次递增语义。

### 7.2 集成测试（`CityRelay.IntegrationTests/Quotations/`）

- `QuotationManagementServiceTests`：提交、修改、议价、还价、接受货主议价、接受、拒绝、撤回。
- `QuotationRecordServiceTests`：历史序号连续、历史内容完整。
- `QuotationConcurrencyTests`：并发提交同一司机同一货源被唯一索引拦截；并发议价序号不重复。
- 资格校验场景：证件无效、车辆未审核、无有效授权、货源不可见、货源已过期、版本不一致。

### 7.3 测试辅助

新增 `QuotationTestHelper`，复用 `FreightTestHelper` 的用户、司机、货源创建能力，并补充车辆、授权、报价的构造方法。

## 8. 与既有实现的衔接风险

| 风险 | 应对 |
| --- | --- |
| 货源侧无锁序号 | 本变更修正为统一写入器 |
| `OperatorType` 语义冲突 | 2026-12-31 已裁定：按代码侧定义执行，基线表设计文档同步修订 |
| 报价金额是否随货主议价改写 | 按 proposal 第 6 节第 2 项的当前决策执行并登记 |
| DB08 依赖 | 接受操作只推进到状态 3，为 DB08 预留接口边界 |
