# 报价与议价（DB07）任务清单

> 勾选状态必须与真实代码和测试结果一致。未实际运行并检查结果，不得勾选。

## 1. 领域层

- [x] 1.1 确认基线 spec（`specs/quotation-and-negotiation/spec.md`）15 条需求与 DB07 表设计约束，梳理状态机与校验清单。
- [x] 1.2 `QuotationStatus` 改为 `: byte` 底层。
- [x] 1.3 `QuotationActionType` 改为 `: byte` 底层。
- [x] 1.4 移除 `QuotationConfiguration` 与 `QuotationRecordConfiguration` 中对应枚举的 `.HasConversion<byte>()`。
- [x] 1.5 新建 `Domain/Rules/QuotationRules.cs`：状态流转、待处理名额标识、金额与币种校验、议价轮次语义。

## 2. 应用层

- [x] 2.1 新建 `Application/Quotations/IQuotationManagementService.cs`。
- [x] 2.2 新建 `Application/Quotations/IQuotationRecordService.cs`。
- [x] 2.3 新建 `Application/Quotations/Models/QuotationModels.cs`（请求与响应 DTO）。
- [x] 2.4 为 `IDriverVehicleAuthorizationService` 补充只读的有效授权查询方法。

## 3. 基础设施层

- [x] 3.1 新建 `Services/Quotations/QuotationRecordWriter.cs`：行锁分配序号并写入历史。
- [x] 3.2 新建 `Services/Quotations/QuotationManagementService.cs`：提交、修改、议价、还价、接受货主议价、接受、拒绝、撤回。
- [x] 3.3 新建 `Services/Quotations/QuotationRecordService.cs`：报价历史查询。
- [x] 3.4 修正 `FreightManagementService.InvalidateActiveQuotationsAsync`，改用统一写入器消除无锁最大序号加一。
- [x] 3.5 `Program.cs` 注册报价服务。

## 4. Web API 层

- [x] 4.1 新建 `Controllers/QuotationController.cs`：提交、修改、议价、还价、接受货主议价、接受、拒绝、撤回、历史查询。
- [x] 4.2 确认接口默认要求已认证用户，操作人身份取自令牌。

## 5. 测试

- [x] 5.1 新建 `UnitTests/Quotations/QuotationRulesTests.cs`：状态流转、名额标识、金额与币种、议价轮次。
- [x] 5.2 新建 `IntegrationTests/Quotations/QuotationTestHelper.cs`：车辆、授权、报价构造辅助。
- [x] 5.3 新建 `IntegrationTests/Quotations/QuotationManagementServiceTests.cs`：完整生命周期。
- [x] 5.4 报价历史测试：历史查询与可见性用例置于 `IntegrationTests/Quotations/QuotationManagementServiceTests.cs`（含 `GetHistory_ByUnrelatedUser_ShouldBeRejected`），历史序号唯一性用例置于 `IntegrationTests/Quotations/QuotationConcurrencyTests.cs`；未单独建 `QuotationRecordServiceTests.cs`。
- [x] 5.5 新建 `IntegrationTests/Quotations/QuotationConcurrencyTests.cs`：并发提交拦截、并发议价序号不重复。

## 6. 验证

- [x] 6.1 `dotnet build CityRelay.sln --no-incremental`：0 错误 0 警告。
- [x] 6.2 单元测试全部通过（93 项，含新增报价规则测试 21 项）。须显式传入 `--settings src/CityRelay.IntegrationTests/.runsettings`：`UnitTests/Vehicles/VehicleManagementServiceTests.cs` 的 19 项依赖 SQL Server，不传 `--settings` 时会被标记为 Inconclusive 跳过（实测 74 通过 / 19 跳过）。
- [x] 6.3 集成测试全部通过（210 项 = 原 185 + 新增报价 25，含 2 项并发用例）。
- [x] 6.4 `openspec validate --all --strict`：14/14 通过（8 基线 spec + 6 change）。
- [x] 6.5 `dotnet ef migrations has-pending-model-changes`：无待变更。
- [x] 6.6 重建模型库与迁移库后与 R3.1 基线逐项比对：差异归零。

## 7. 文档同步

- [x] 7.1 `README.md`：能力清单、验证记录、待办清单（DB07 标记已完成、枚举计数校准为 29/26/3、`OperatorType` 裁定时机改为 DB08 前）。
- [x] 7.2 `docs/openspec/docs/08-已知限制与待验证事项.md`：报价模块条目（并发验证、事务验证、业务集成验证移入已完成）。
- [x] 7.3 `docs/AI_HANDOFF_PROMPT.md`：工作顺序推进至 DB08（DB07 标记已完成，并从「尚未实现」清单移除）。
- [x] 7.4 `.workbuddy/memory/2026-12-31.md`：追加本阶段工作日志。

## 8. 遗留与待确认

- [x] 8.1 `OperatorType` 1—4 语义已裁定（2026-12-31）：以代码定义为准 —— 1 司机、2 货主、3 系统、4 平台后台管理员。两份基线表设计文档（`DB07/20_QuotationRecords.md`、`DB08/22_FreightDealRecords.md`）已同步修订；代码枚举定义与数据库结构（列类型 `TINYINT`、CHECK 约束）均不变，已写入的 `OperatorType.System`（=3）记录语义正确。**DB08 成交历史写入的阻塞解除。**
- [ ] 8.2 货主发起议价时是否立即改写报价金额，待确认（当前不改写）。
- [ ] 8.3 司机修改报价金额的定价模式限制，待确认（当前固定价格模式要求仍等于预期价）。
- [ ] 8.4 货主拒绝后司机可否重新报价，待确认（当前允许，旧报价历史保留）。
- [ ] 8.5 议价中货主可否直接接受，待确认（当前允许）。
- [ ] 8.6 报价推进到已接受与已成交的边界，待确认（当前 DB07 只到已接受，DB08 负责已成交）。
- [ ] 8.7 后台 RBAC 权限判定未实现，报价接口暂不校验平台角色。
