# 撮合成交记录（DB08）任务清单

## 1. 领域层

- [x] 1.1 `FreightDealStatus` 改为 `: byte` 底层，移除配置中的 `HasConversion<byte>()`。
- [x] 1.2 新建 `Enums/FreightDealActionType.cs`（1 成交创建、2 申请解除、3 确认解除、4 拒绝解除、5 管理员取消）。
- [x] 1.3 `FreightDealRecord` 的 `ActionType` / `PreviousDealStatus` / `CurrentDealStatus` 强类型化，配置保持列类型与约束不变。
- [x] 1.4 新建 `Rules/FreightDealRules.cs`：动作流转矩阵、目标状态与动作类型映射、终态判定、原因与备注校验、当事人判定。

## 2. 应用层

- [x] 2.1 新建 `Deals/IFreightDealService.cs`：详情、按货源查询、历史、申请解除、确认解除、拒绝解除、管理员取消。
- [x] 2.2 新建 `Deals/Models/DealModels.cs`：`FreightDealDto`、`FreightDealRecordDto` 与四个请求模型。

## 3. 基础设施层

- [x] 3.1 新建 `Services/Deals/FreightDealWriter.cs`：并发安全序号分配（`UPDLOCK, ROWLOCK` + 锁定后取最大序号）与历史写入。
- [x] 3.2 新建 `Services/Deals/FreightDealService.cs`：四类状态变更操作与查询、可见性校验、管理员账户校验。
- [x] 3.3 补完 `QuotationManagementService.AcceptAsync`：货源行 → 报价行加锁、报价推进已成交、创建 `FreightDeals` 与快照、成交首条历史、其他报价失效、货源改成交，全部同事务。
- [x] 3.4 `QuotationManagementService.SubmitAsync` 增加货源行锁与锁定后二次校验。
- [x] 3.5 唯一约束冲突（2601/2627）转换为可读业务错误。

## 4. Web API 层

- [x] 4.1 新建 `Controllers/DealController.cs`，路由 `api/deals`，7 个端点。
- [x] 4.2 `Program.cs` 注册 `FreightDealWriter` 与 `IFreightDealService`。

## 5. 测试

- [x] 5.1 单元测试 `UnitTests/Deals/FreightDealRulesTests.cs`：流转矩阵、映射、终态、校验边界、当事人判定。
- [x] 5.2 集成测试 `IntegrationTests/Deals/FreightDealServiceTests.cs`：解除申请 / 确认 / 拒绝 / 取消 / 查询与可见性。
- [x] 5.3 集成测试 `IntegrationTests/Deals/FreightDealAcceptTests.cs`：接受事务闭环、快照、失效、唯一性、版本与状态校验。
- [x] 5.4 集成测试 `IntegrationTests/Deals/FreightDealConcurrencyTests.cs`：历史序号并发安全、并发接受、接受与提交互斥（3 项）。
- [x] 5.5 同步修正 DB07 既有集成测试中「接受后报价状态与历史条数」的断言。

## 6. 验证

- [x] 6.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 6.2 单元测试全部通过（105/105，含新增成交规则 12 项；须带 `--settings src/CityRelay.IntegrationTests/.runsettings`）。
- [x] 6.3 集成测试全部通过（236/236，含新增成交用例 26 项）。
- [x] 6.4 `openspec validate --all --strict` 通过（15/15）。
- [x] 6.5 `dotnet ef migrations has-pending-model-changes` 无待变更（枚举化未产生模型快照变化）。
- [x] 6.6 基线结构比对：重建 `CityRelay_EfModel` 后 TableDiff/ColumnDiff/ForeignKeyDiff/IndexDiff/CheckDiff 全为 0，两侧计数一致（25 表 / 354 列 / 56 外键 / 95 索引 / 72 CHECK / 66 默认约束），`02_建库后结构核验.sql` 25 张表全部 OK。

## 7. 文档同步

- [x] 7.1 `README.md`：能力清单、变更清单、待办清单、验证记录。
- [x] 7.2 `docs/openspec/docs/08-已知限制与待验证事项.md`：已完成项与遗留项更新。
- [x] 7.3 `docs/AI_HANDOFF_PROMPT.md`：工作顺序推进至 DB13 及后续项。
- [x] 7.4 `.workbuddy/memory/2026-12-31.md`：追加本阶段工作日志。

## 8. 遗留与待确认

- [ ] 8.1 后台 RBAC 角色权限校验未落地，管理员操作当前仅校验账户存在且状态正常。
- [ ] 8.2 `AuditLogs` 审计写入（DB13）未接入，`REQ-DEAL-013` 的「必要的审计记录」待 DB13 统一设计。
- [ ] 8.3 成交解除或取消后货源保持已成交、不自动重新开放；是否允许货主重新上架由货源模块规则另行决定。
- [ ] 8.4 成交后货源 `FreightVersion` 是否递增未定义，本次保持不变（成交记录复合外键引用该版本）。
