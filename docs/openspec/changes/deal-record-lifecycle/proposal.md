# 变更提案：撮合成交记录（DB08）

## 1. 变更背景

R3.1 的 `FreightDeals`（成交主表）与 `FreightDealRecords`（成交操作历史）实体、EF Core 配置与初始 Migration 已落地，但**应用层没有任何业务能力**：

- `QuotationManagementService.AcceptAsync` 只把报价推进到「已接受（3）」并写一条报价历史，**不创建成交记录、不推进到「已成交（7）」、不失效其他报价、不更新货源状态**。
- `FreightDeals` 的唯一约束、复合外键、状态与解除字段一致性 CHECK 约束均无写入路径，处于「未被验证」状态。
- 解除申请、解除审核、解除拒绝、管理员取消四类操作完全没有实现。
- `FreightDealStatus` 仍是 `int` 底层，`FreightDealRecord.ActionType` 仍是裸 `byte`，与 DB07 已完成的枚举化做法不一致。

基线 `specs/deal-record/spec.md` 的 REQ-DEAL-013 明确要求：接受报价、创建成交、报价推进到已成交、其他报价失效、货源改为成交必须**同一事务**完成。因此 DB08 必须改动报价接受流程本身，把 DB07 停在中途的事务补完。

## 2. 变更目标

1. 补完接受报价事务：报价 → 已成交（7）、创建 `FreightDeals`（含完整快照）、失效同货源其他未完成报价并写报价历史、货源 → 已成交（7），全部同事务。
2. 实现解除申请、解除审核（通过/拒绝）、管理员取消四类操作，均与历史记录同事务。
3. 成交历史序号并发安全；成交编号、记录编号唯一。
4. 完成枚举化：`FreightDealStatus` 改为 `: byte` 底层，新建 `FreightDealActionType`，`FreightDealRecord` 的 `ActionType` / `PreviousDealStatus` / `CurrentDealStatus` 强类型化。
5. 提供成交详情、按货源查询、成交历史查询接口，落实可见性边界。

## 3. 范围

### 3.1 包含

- 领域规则：`FreightDealRules`（状态流转、申请/审核/取消前置条件、原因与备注校验、操作人类型判定）。
- 枚举化：`FreightDealStatus`、新建 `FreightDealActionType`。
- 应用层契约与 DTO：`IFreightDealService`、`DealModels`。
- 基础设施：`FreightDealWriter`（并发安全序号与历史写入）、`FreightDealService`、`QuotationManagementService` 接受事务补完与货源行锁。
- Web API：`DealController` 与 DI 注册。
- 自动化测试：领域规则单元测试、服务集成测试、并发测试。

### 3.2 不包含

- 审计日志写入（`AuditLogs` 属 DB13，本变更遵循既有做法不写审计表；REQ-DEAL-013 中的「必要的审计记录」在 DB13 落地时统一接入）。
- 后台 RBAC 角色权限判定。管理员操作仅校验操作人账户存在且状态正常，与既有车辆/司机/货源审核服务一致。
- 运输履约、支付结算、消息通知等一期范围外能力。
- 货源解除或取消后自动重新开放（基线 REQ-DEAL-011 明确禁止）。
- 数据库结构、EF 模型快照与 Migration 变更：本次无结构变化。

## 4. 兼容性要求

- 不新增、不删除、不重编号任何数据表；不修改 R3.1 基线 SQL 脚本。
- 枚举化后 EF 模型快照零变化，数据库列类型仍为 `TINYINT`。
- 报价接口 `POST api/quotations/{id}/accept` 路径与请求不变，但响应语义变化：`QuotationStatus` 由「已接受（3）」改为「已成交（7）」，历史记录数由 2 条变为 3 条（新增系统成交记录）。此为基线 REQ-DEAL-013 要求的既定行为，DB07 集成测试需同步更新。
- 报价提交（`SubmitAsync`）增加货源行锁与二次校验，对外行为不变。

## 5. 已确认的业务语义

以下四项基线未定义，已由项目负责人于 2026-12-31 确认：

| 项 | 结论 |
| --- | --- |
| 解除申请主体（`ActionType=2`） | **货主或成交司机任一方**均可申请，须填写原因 |
| 解除审核主体（`ActionType=3/4`） | **平台后台管理员**审核；确认解除记 3，拒绝解除记 4 |
| 管理员取消适用范围（`ActionType=5`） | 成交有效（1）与解除处理中（2）**均可**由管理员取消 |
| 管理员操作鉴权 | 当前**仅校验操作人账户存在且状态正常**；RBAC 落地后补角色与权限校验 |

成交历史 `OperatorType` 按已裁定口径写入：**1 司机、2 货主、3 系统、4 平台后台管理员**。

### 操作类型与操作人类型映射

| 动作 | `ActionType` | 操作人 | `OperatorType` | `OperatorUserId` |
| --- | --- | --- | --- | --- |
| 成交创建 | 1 | 货主 | 2 货主 | 货主用户 ID |
| 申请解除 | 2 | 申请人（货主或司机） | 2 货主 / 1 司机 | 申请人用户 ID |
| 确认解除 | 3 | 平台后台管理员 | 4 平台后台管理员 | 管理员用户 ID |
| 拒绝解除 | 4 | 平台后台管理员 | 4 平台后台管理员 | 管理员用户 ID |
| 管理员取消 | 5 | 平台后台管理员 | 4 平台后台管理员 | 管理员用户 ID |

## 6. 关键技术决策

### 6.1 接受事务的锁定顺序

统一按 **货源行 → 报价行** 顺序加锁（`UPDLOCK, ROWLOCK`），与货源修改路径（先改货源再失效报价）一致，避免两者交叉时死锁。报价提交同样先锁货源行，防止接受事务失效其他报价期间并发插入新的有效报价。

### 6.2 成交历史序号

延续 DB07 方案：`FreightDealWriter.AllocateSequenceNumberAsync` 在事务内以 `SELECT * FROM dbo.FreightDeals WITH (UPDLOCK, ROWLOCK)` 锁定成交主记录后取 `MAX(SequenceNumber)+1`。禁止无锁 `MAX+1`。

### 6.3 接受事务内的两次 `SaveChanges`

第一次保存报价「已接受」状态与报价历史并插入 `FreightDeals` 以获得自增 `Id`；第二次写入成交首条历史（序号 1）、报价「已成交」与系统成交历史、失效其他报价、货源改状态。两次保存位于同一事务，任一失败整体回滚。

### 6.4 快照字段来源

成交快照全部取自成交时刻数据库中的货源行与车辆行，地址密文按值复制（`ToArray()`），后续货源或车辆修改不会影响已保存快照。

## 7. 待确认事项（不阻塞本阶段实现）

1. 成交后货源保持「已成交（7）」，解除或取消后**不自动**重新开放；是否允许货主重新上架由货源模块规则另行决定（沿用 `freight-publishing-and-audit` 第 6 节待确认项）。
2. `AuditLogs` 审计写入时机与 `TraceId` 来源在 DB13 落地时统一设计。
3. 管理员操作的角色权限校验待 RBAC 落地后补强。

## 8. 与既有模块的衔接

| 既有模块 | 衔接点 |
| --- | --- |
| DB07 `QuotationManagementService.AcceptAsync` | 接受事务补完成交创建、状态推进到 7、其他报价失效、货源改状态 |
| DB07 `SubmitAsync` | 增加货源行锁与锁定后二次校验 |
| DB06 货源 | 读取快照字段；成交后 `FreightStatus = Dealed`；不自动恢复 |
| DB05 车辆 / DB04 司机 | 复用 `IDriverQualificationService`、`IDriverVehicleAuthorizationService` 做接受前资格与授权复检 |
| DB13 审计 | 本阶段不写 `AuditLogs`，登记为遗留 |

## 9. 验证方式

- 构建：`dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- 单元测试：新增成交规则测试全部通过。
- 集成测试：接受成交、唯一性、解除申请、解除审核、拒绝、管理员取消、可见性、并发序号与并发申请用例全部通过。
- `openspec validate --all --strict` 通过。
- `dotnet ef migrations has-pending-model-changes` 无待变更（结构零变化）。
