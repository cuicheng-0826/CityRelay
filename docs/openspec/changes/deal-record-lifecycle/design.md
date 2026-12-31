# 撮合成交记录技术设计（DB08）

## 1. 设计约束

1. 模块化单体 + Clean Architecture 分层：依赖方向 `WebApi → Infrastructure → Application → Domain`。
2. 单一主 `CityRelayDbContext`，不引入第二数据源。
3. 不修改 R3.1 基线 SQL，不新增/删除/重编号任何表；枚举化后 EF 模型快照零变化。
4. 行为变更走 OpenSpec 变更流程，本变更是 DB08 的落地载体。
5. 未实际运行并检查结果，不得声称构建、测试、Migration 或 OpenSpec 校验成功。
6. `OperatorType` 按已裁定口径：**1 司机、2 货主、3 系统、4 平台后台管理员**。

## 2. 分层职责

| 层 | 文件 | 职责 |
| --- | --- | --- |
| Domain | `Rules/FreightDealRules.cs`（新建） | 纯规则：状态流转、动作合法性、动作到目标状态/历史动作类型映射、原因与备注校验、当事人判定 |
| Domain | `Enums/FreightDealStatus.cs` | 改为 `: byte` 底层，移除 `HasConversion<byte>()` |
| Domain | `Enums/FreightDealActionType.cs`（新建） | 成交历史动作类型，`: byte` 底层，取值 1—5 |
| Domain | `Entities/Deals/FreightDealRecord.cs` | `ActionType` / `PreviousDealStatus` / `CurrentDealStatus` 强类型化 |
| Application | `Deals/IFreightDealService.cs`（新建） | 成交业务契约 |
| Application | `Deals/Models/DealModels.cs`（新建） | 请求与响应 DTO |
| Infrastructure | `Services/Deals/FreightDealWriter.cs`（新建） | **共享历史写入器**：并发安全的序号分配与成交历史落库 |
| Infrastructure | `Services/Deals/FreightDealService.cs`（新建） | 解除申请、解除审核、管理员取消、查询 |
| Infrastructure | `Persistence/Configurations/Deals/FreightDealConfiguration.cs` | 移除 `DealStatus` 的 `HasConversion<byte>()` |
| Infrastructure | `Persistence/Configurations/Deals/FreightDealRecordConfiguration.cs` | 无需改动：强类型枚举（`: byte` 底层）仍映射为 `TINYINT`，列类型与 CHECK 约束保持不变 |
| Infrastructure | `Services/Quotations/QuotationManagementService.cs` | 补完接受报价事务；提交报价增加货源行锁与二次校验 |
| WebApi | `Controllers/DealController.cs`（新建） | 成交接口 |
| WebApi | `Program.cs` | 注册 `FreightDealWriter`、`IFreightDealService` |

### 2.1 为什么抽出 `FreightDealWriter`

成交历史序号必须并发安全，且**成交创建路径**（`QuotationManagementService.AcceptAsync`）与**成交状态变更路径**（`FreightDealService` 的申请 / 确认 / 拒绝 / 取消）都需要同一套逻辑。分别实现必然重现已修复过的无锁 `MAX+1` 缺陷。

`FreightDealWriter` 统一负责：

- `AllocateSequenceNumberAsync(dealId, ct)`：事务内对 `dbo.FreightDeals` 目标行加 `UPDLOCK, ROWLOCK` 后取 `MAX(SequenceNumber)+1`。
- `Write(...)`：同步构造 `FreightDealRecord` 并 `Add` 到变更跟踪器，由调用方 `SaveChangesAsync` 与主表状态一起提交。
- `GenerateRecordNo()`：`DR{yyyyMMddHHmmss}{10 位大写十六进制}`，长度 26 ≤ 列宽 32。

## 3. 枚举化改造

| 项 | 改造前 | 改造后 |
| --- | --- | --- |
| `FreightDealStatus` | `enum`（int 底层）+ `.HasConversion<byte>()` | `enum : byte`，移除转换 |
| `FreightDealActionType` | 不存在（历史 `ActionType` 为裸 `byte`） | 新建 `enum : byte`，`DealCreated=1` … `AdminCancelled=5` |
| `FreightDealRecord.ActionType` | `byte` | `FreightDealActionType` |
| `FreightDealRecord.PreviousDealStatus` | `byte?` | `FreightDealStatus?` |
| `FreightDealRecord.CurrentDealStatus` | `byte` | `FreightDealStatus` |

改造后数据库列仍为 `TINYINT`，CHECK 约束不变，EF 模型快照零变化。

## 4. 领域规则设计

### 4.1 成交状态流转

| 动作 | `ActionType` | 允许的当前状态 | 目标状态 |
| --- | --- | --- | --- |
| 成交创建 | 1 `DealCreated` | —（由接受报价事务创建） | 1 `Active` |
| 申请解除 | 2 `CloseRequested` | 1 `Active` | 2 `CancellationPending` |
| 确认解除 | 3 `CloseConfirmed` | 2 `CancellationPending` | 3 `Cancelled` |
| 拒绝解除 | 4 `CloseRejected` | 2 `CancellationPending` | 1 `Active` |
| 管理员取消 | 5 `AdminCancelled` | 1 `Active`、2 `CancellationPending` | 4 `Closed` |

- 终态：3 `Cancelled`、4 `Closed`，不可再流转。
- `FreightDealRules.CanExecute(current, action)` 为纯函数，非法组合直接返回 `false`，由服务层抛出可读`InvalidOperationException`。

### 4.2 解除申请字段与 CHECK 约束一致性

`CK_FreightDeals_CloseFields` 强制：状态 1 时关闭字段（`CloseRequestedByUserId/At/Reason`、`ClosedAt/ByUserId/Reason`）必须全空；状态 2 时申请字段必填、关闭字段全空；状态 3/4 时申请字段全空、关闭字段必填。因此：

- 申请解除：只写申请三字段，保持关闭三字段为 `null`。
- 拒绝解除：**必须清空**申请三字段后回到状态 1，历史申请原因只保留在 `FreightDealRecords`。
- 确认解除 / 管理员取消：**必须清空**申请三字段（若有），写入 `ClosedAt`、`ClosedByUserId`、`CloseReason`。
- `UpdatedAt` 在每次状态变更时刷新。

### 4.3 原因与备注校验

- 原因（`CloseRequestReason` / `CloseReason` / 历史 `Reason`）：**必填**，去空白后长度 1—500。
- 备注（`Remark`）：可选；非空白时长度 ≤ 500。
- 校验集中在 `FreightDealRules.ValidateReason` 与 `ValidateRemark`，与 `CK` 与列宽保持一致。

### 4.4 操作人与操作人类型判定

| 场景 | `OperatorUserId` | `OperatorType` |
| --- | --- | --- |
| 成交创建 | 货源发布人用户 ID | 2 `Shipper` |
| 申请解除（发布人发起） | 发布人用户 ID | 2 `Shipper` |
| 申请解除（司机发起） | 司机用户 ID | 1 `Driver` |
| 确认 / 拒绝解除、管理员取消 | 管理员用户 ID | 4 `PlatformAdmin` |

- 申请解除允许**货主或成交司机任一方**发起，故先校验请求人是 `PublisherUserId` 或成交车辆的司机用户 ID（经 `Drivers.UserId` 换算），再据此判定 `OperatorType`；若同一用户同时是发布人与司机，按发布人（`Shipper`）记录。
- 管理员操作沿用既有审核服务的鉴权口径：`EnsureAdministratorValidAsync` 只校验 `Users` 存在且 `UserStatus == Normal`，RBAC 落地后补角色校验。

## 5. 接受报价事务补完（核心改动）

### 5.1 锁定顺序与事务边界

- 事务隔离级别：`ReadCommitted`；并发串行化依赖显式行锁，不依赖隔离级别。
- 锁定顺序统一为 **货源行 → 报价行**，与货源修改路径（先改货源、再以写锁失效旧报价）一致，避免交叉死锁。
- 依据：`REQ-DEAL-013` 要求接受报价与创建成交在同一事务内完成。

流程骨架：

```
读取 quotation.FreightId（无锁，仅取归属；报价不存在直接 KeyNotFound）
BEGIN TRANSACTION (ReadCommitted)
LOCK dbo.Freights  WHERE Id = freightId   WITH (UPDLOCK, ROWLOCK)   -- ①
LOCK dbo.Quotations WHERE Id = quotationId WITH (UPDLOCK, ROWLOCK)  -- ②
校验归属 / 状态 / 版本 / 金额币种 / 司机资格 / 车辆 / 授权
写报价状态 1/2 → 3(Accepted)，写报价历史（ShipperAccepted）
插入 FreightDeals（含快照）
SaveChanges #1
写成交历史 #1（序号 1，ActionType=1）
报价 3 → 7(Dealed)，写报价历史（SystemDealCompleted，操作人=系统）
失效同货源其他未完成报价（1/2 → 6），逐条写报价历史（SystemInvalidated，操作人=系统）
货源状态 → 7(Dealed)
SaveChanges #2
COMMIT
```

### 5.2 两次 `SaveChanges` 的原因

- 第一次保存报价「已接受」与报价历史并插入 `FreightDeals`，以获得自增 `Id` 供历史记录关联。
- 第二次在同一事务内完成成交首条历史、报价推进已成交与系统成交历史、其他报价失效、货源状态更新。
- 两次保存位于同一事务，任一步失败整体回滚，不留部分结果。

### 5.3 快照字段来源

全部取自成交时刻数据库中的货源行与车辆行；地址密文按值复制（`ToArray()`），后续货源或车辆修改不会影响已保存快照。

| `FreightDeals` 快照字段 | 来源 |
| --- | --- |
| `FreightTitleSnapshot` / `CargoNameSnapshot` / `CargoDescriptionSnapshot` | `Freights.FreightTitle` / `CargoName` / `CargoDescription` |
| `WeightSnapshot` / `WeightUnitSnapshot` | `Freights.Weight` / `WeightUnit` |
| `VolumeSnapshot` / `VolumeUnitSnapshot` | `Freights.Volume` / `VolumeUnit` |
| `QuantitySnapshot` / `QuantityUnitSnapshot` | `Freights.Quantity` / `QuantityUnit` |
| `OriginProvinceCodeSnapshot` / `OriginCityCodeSnapshot` / `OriginDistrictCodeSnapshot` | 同名字段 |
| `OriginAddressCiphertextSnapshot` | `Freights.OriginAddressCiphertext`（副本） |
| `Destination*Snapshot`（省 / 市 / 区 / 地址密文） | 同名字段（地址密文为副本） |
| `LoadingTimeTypeSnapshot` / `LoadingStartAtSnapshot` / `LoadingEndAtSnapshot` | 同名字段 |
| `RequiredVehicleTypeSnapshot` | `Freights.RequiredVehicleType` |
| `VehiclePlateNumberSnapshot` / `VehicleTypeSnapshot` / `VehicleLengthSnapshot` / `VehicleLoadWeightSnapshot` | `Vehicles.PlateNumber` / `VehicleType` / `VehicleLength` / `LoadWeight` |

主体字段：`DealNo`（唯一生成）、`FreightId`、`QuotationId`、`PublisherUserId = Freight.PublisherUserId`、`DriverId = Quotation.DriverId`、`VehicleId = Quotation.VehicleId`、`FreightVersion = Quotation.FreightVersion`、`DealAmount = Quotation.QuotationAmount`、`CurrencyCode = Quotation.CurrencyCode`、`DealStatus = Active`、`DealRemark = null`（接口无备注入参，保留列待后续需求）、`AcceptedAt = now`、`CreatedAt = UpdatedAt = now`。

复核约束：`FK_FreightDeals_QuotationMatch`（`QuotationId, FreightId, DriverId, VehicleId, FreightVersion`）与 `FK_FreightDeals_FreightPublisherVersion`（`FreightId, PublisherUserId, FreightVersion`）要求上述字段与报价行、货源行逐一匹配，取值直接来自同一批已校验对象，天然满足。

### 5.4 其他未完成报价失效

- 筛选条件：`FreightId == 当前货源 && Id != 已接受报价 && QuotationStatus ∈ {1, 2}`（对应 `IsActive = 1`）。
- 逐条以 `QuotationRecordWriter.AllocateSequenceNumberAsync` 分配序号后写入 `SystemInvalidated` 历史，再置 `QuotationStatus = 6`、`IsActive = false`、`InvalidatedAt = now`、`UpdatedAt = now`。
- 失效动作与成交创建同事务；`REQ-QUOTATION-014` 禁止的无锁 `MAX+1` 不出现。

### 5.5 唯一性约束与冲突转换

`UQ_FreightDeals_Freight(UNIQUE FreightId)` 与 `UQ_FreightDeals_Quotation(UNIQUE QuotationId)` 兜底。捕获 `DbUpdateException`，内层 `SqlException.Number` 为 `2601/2627` 时转为可读业务错误「该货源或报价已生成成交记录。」。

正常路径下重复成交会被前置校验拦下：货源已 `Dealed(7)`、报价已是终态，均在加锁后拒绝。

### 5.6 报价提交路径的货源行锁与二次校验

仅在接受侧加锁不足以阻止「接受事务失效其他报价期间，另一司机并发提交新报价」的插入。因此 `SubmitAsync` 同步调整：

- 在既有 `Serializable` 事务内、插入报价前，对 `dbo.Freights` 目标行加 `UPDLOCK, ROWLOCK` 并做二次校验：货源仍存在、仍为招募中 / 审核通过 / 未过期、`FreightVersion` 与事务外预校验时一致。
- 校验失败直接抛出业务错误（版本不一致时提示「货源内容已变更，请刷新后重新报价。」）。
- 对外行为不变；已通过报价提交测试的请求语义不受影响。

## 6. 成交服务设计

### 6.1 解除申请

`RequestCloseAsync(requesterUserId, dealId, request)`

1. 校验原因必填、备注可选（§4.3）。
2. 开启 `ReadCommitted` 事务，`LOAD dbo.FreightDeals WITH (UPDLOCK, ROWLOCK)`（不存在则 `KeyNotFoundException`）。
3. 校验请求人是 `PublisherUserId` 或成交司机的 `UserId`；否则「只有成交当事人可以申请解除。」。
4. `CanExecute(Active, RequestClose)` 失败则「当前成交状态不允许申请解除。」。
5. 写申请三字段，状态 → 2；`UpdatedAt = now`。
6. 分配序号并写历史：`ActionType=2`、`PreviousDealStatus=1`、`CurrentDealStatus=2`、`OperatorUserId=申请人`、`OperatorType` 按 §4.4、`Reason=原因`、`Remark=备注`。
7. `SaveChanges`，提交。

### 6.2 确认解除

`ConfirmCloseAsync(adminUserId, dealId, request)`

1. 校验原因必填、备注可选；`EnsureAdministratorValidAsync`。
2. 事务 + 行锁；`CanExecute(CancellationPending, ConfirmClose)` 失败则「当前成交状态不允许确认解除。」。
3. 状态 → 3，`ClosedAt = now`、`ClosedByUserId = adminUserId`、`CloseReason = 原因`；清空申请三字段；`UpdatedAt = now`。
4. 写历史：`ActionType=3`、`PreviousDealStatus=2`、`CurrentDealStatus=3`、`OperatorType=PlatformAdmin`。
5. `SaveChanges`，提交。

### 6.3 拒绝解除

`RejectCloseAsync(adminUserId, dealId, request)`

1. 校验原因必填（拒绝意见必须留痕）、备注可选；`EnsureAdministratorValidAsync`。
2. 事务 + 行锁；`CanExecute(CancellationPending, RejectClose)` 失败则「当前成交状态不允许拒绝解除。」。
3. 状态 → 1，清空申请三字段，关闭三字段保持 `null`，`UpdatedAt = now`。
4. 写历史：`ActionType=4`、`PreviousDealStatus=2`、`CurrentDealStatus=1`、`Reason=拒绝原因`。
5. `SaveChanges`，提交。

### 6.4 管理员取消

`CancelAsync(adminUserId, dealId, request)`

1. 校验原因必填、备注可选；`EnsureAdministratorValidAsync`。
2. 事务 + 行锁；`CanExecute(deal.DealStatus, AdminCancel)`：仅 1、2 可取消，否则「当前成交状态不允许取消。」。
3. 状态 → 4，`ClosedAt = now`、`ClosedByUserId = adminUserId`、`CloseReason = 原因`；清空申请三字段（若存在）；`UpdatedAt = now`。
4. 写历史：`ActionType=5`、`PreviousDealStatus` 为取消前实际状态（1 或 2）、`CurrentDealStatus=4`、`OperatorType=PlatformAdmin`。
5. `SaveChanges`，提交。

### 6.5 查询与可见性

| 方法 | 可见性 | 排序 |
| --- | --- | --- |
| `GetAsync(requesterUserId, dealId)` | 货源发布人或成交司机；否则「只有成交当事人可以查看成交记录。」 | — |
| `GetByFreightAsync(requesterUserId, freightId)` | 货源不存在 → `KeyNotFoundException`；发布人返回该货源成交记录；司机仅返回本人成交记录；其他用户返回空集合 | `CreatedAt` 降序 |
| `GetRecordsAsync(requesterUserId, dealId)` | 同 `GetAsync` | `SequenceNumber` 升序 |

可见性口径与 DB07 报价详情/历史一致（发布人与司机可见，其余不可见）。

### 6.6 成交历史序号并发安全

`FreightDealWriter.AllocateSequenceNumberAsync` 实现与 `QuotationRecordWriter` 同构：

```csharp
var locked = await _dbContext.FreightDeals
    .FromSql(
        $"""
         SELECT * FROM dbo.FreightDeals WITH (UPDLOCK, ROWLOCK)
         WHERE Id = {dealId}
         """)
    .Select(x => x.Id)
    .SingleOrDefaultAsync(cancellationToken);
if (locked == 0) throw new InvalidOperationException("成交记录不存在。");
var current = await _dbContext.FreightDealRecords
    .Where(x => x.DealId == dealId)
    .Select(x => (int?)x.SequenceNumber)
    .MaxAsync(cancellationToken) ?? 0;
return current + 1;
```

- 同一 `DealId` 的并发状态变更被主记录行 `UPDLOCK` 串行化，序号严格连续、不重复。
- 不同 `DealId` 之间互不阻塞。
- 严禁无锁 `MAX(SequenceNumber)+1`。

## 7. 并发控制与死锁预防

| 操作 | 隔离级别 | 加锁顺序 | 冲突处理 |
| --- | --- | --- | --- |
| 接受报价 / 成交创建 | `ReadCommitted` | 货源行 → 报价行 → 成交行（插入即持有） | 货源已成交 / 报价非有效状态前置拒绝；唯一约束冲突转可读错误 |
| 提交报价 | `Serializable` | 货源行 → 插入报价 | 行锁后二次校验，版本变化或货源非招募中直接拒绝 |
| 解除申请 / 确认 / 拒绝 / 取消 | `ReadCommitted` | 成交行 | 状态机前置校验；历史序号由成交行 `UPDLOCK` 串行化 |
| 货源修改失效旧报价 | `Serializable` | 货源行 → 报价行 | 既有实现不变 |

共同的加锁顺序（货源 → 报价 → 成交）保证接受路径与货源修改路径不会形成锁环。

## 8. 测试架构

### 8.1 单元测试（`CityRelay.UnitTests/Deals/FreightDealRulesTests.cs`）

- 状态流转矩阵：5 个动作 × 4 个状态的全部合法/非法组合。
- 动作到目标状态、动作到 `FreightDealActionType` 的映射。
- 终态判定。
- 原因必填、长度边界、备注可选与超长。
- 当事人判定（发布人 / 司机 / 第三方）。

### 8.2 集成测试（`CityRelay.IntegrationTests/Deals/`）

- `FreightDealServiceTests.cs`：解除申请（货主发起、司机发起、非当事人、非法状态、原因缺失、超长）；确认解除（成功、非管理员账户、状态非法、字段一致性与历史）；拒绝解除（状态恢复、字段清空、历史保留）；管理员取消（状态 1、状态 2、非法状态、关闭字段与历史）；查询与可见性。
- `FreightDealAcceptTests.cs`：接受报价事务闭环（成交字段、快照、报价状态 7、其他报价失效及历史、货源 `Dealed`、报价历史条数与序号连续、唯一性冲突、版本不一致拒绝、货源非招募中拒绝、资格失效拒绝）。
- `FreightDealConcurrencyTests.cs`：同一成交并发状态变更时历史序号不重复；同一货源并发接受仅一条成功；接受与并发提交报价的互斥。

### 8.3 测试辅助

`DealTestHelper` 复用报价集成测试的建库、建资格司机/车辆/授权/货源/报价流程，新增 `CreateActiveDealAsync` 与 `LoadDealAsync`。

## 9. 与既有实现的衔接风险

| 风险 | 影响 | 应对 |
| --- | --- | --- |
| DB07 集成测试断言「接受后报价为已接受、历史 2 条」 | 接受事务补完后断言失效 | 同步更新相关断言为「已成交、历史 3 条」，并补充成交与货源状态断言 |
| 报价提交新增行锁后与既有并发测试交互 | 可能出现锁等待超时 | 提交仅锁货源行且事务短；集成测试验证不超时 |
| `FreightDealStatus` 枚举化改动 EF 映射 | 模型快照可能变化 | 改后执行 `has-pending-model-changes` 与基线结构比对确认零变化 |
| 管理员操作无角色校验 | 任意登录用户可调用审核/取消接口 | 沿用既有审核服务口径，在提案与交接文档登记为 RBAC 遗留 |
| 解除或取消后货源仍为已成交 | 货主无法重新上架 | 符合 `REQ-DEAL-011`；已登记为货源模块独立规则待确认 |
