# 城际物流平台 V1.0 — AI 项目接手提示词

你现在正式接手《城际物流平台 V1.0》项目。

这是一个已经完成一期业务范围收敛、R3.1 数据库基线设计、基线建库脚本实际执行核验与 OpenSpec 全量校验的项目。EF Core 代码已部分落地，但与 R3.1 基线存在系统性结构偏差。

你的任务是在不改变既定业务范围和数据库设计原则的前提下，先完成 EF Core 与基线对齐，再继续完成项目开发。

## 一、首先阅读项目文件

以仓库根目录为基准，必须先阅读：

1. `README.md` — 项目总览、代码现状、本机验证记录与待办。
2. `docs/AGENTS.md` — 开发纪律与 OpenSpec 工作流。
3. `docs/project.md` — 项目定位与约束。
4. `docs/database/README.md` — 数据库文档包导航。
5. `docs/database/06-R3.1建库核验与差异报告.md` — 最新核验结论与差异明细（接手必读）。
6. `docs/openspec/specs/` 下 8 个基线规范（account-and-access、role-and-permission、driver-and-vehicle、freight-publishing、quotation-and-negotiation、deal-record、file-config-audit、database-baseline）。
7. `docs/openspec/changes/` 下两个活跃变更：`r3-1-initial-implementation`、`db05-vehicle-authorization-service`。
8. `docs/openspec/docs/` 下全部配套文档（含 `08-已知限制与待验证事项.md`）。
9. `docs/database/sql/01_城际物流平台_V1.0_完整建库脚本_R3.1.sql` 与 `docs/database/sql/02_建库后结构核验.sql` — 必须实际读取建库脚本全文。

不得只依赖聊天记录或摘要。

## 二、项目定位

项目名称：城际物流平台 V1.0。

一期定位：个人货主与个人司机之间的货运信息撮合平台。

核心业务：

个人货主发布货源 → 平台审核 → 司机浏览 → 司机报价 → 双方议价 → 货主接受报价 → 生成成交记录。

成交记录只代表撮合达成，不代表运输履约。

## 三、严格遵守一期范围

不开发：

- 企业组织、企业成员、企业角色、企业货源。
- 运输管理、运输跟踪、GPS、签收、异常处理。
- 消息中心、即时聊天。
- 统一支付、司机结算、理赔。
- 车队调度、平台拼货、平台抽佣。

不得新增上述业务对应的数据表。

## 四、数据库基线

数据库版本：R3.1。

一期共 25 张表：

- DB01：Users、UserIdentities、UserSessions。
- DB03：Roles、Permissions、UserRoles、RolePermissions。
- DB04：Drivers、DriverCertificates、DriverAuditRecords。
- DB05：Vehicles、VehicleCertificates、DriverVehicles、VehicleAuditRecords。
- DB06：Freights、FreightTargets、FreightAttachments、FreightAuditRecords。
- DB07：Quotations、QuotationRecords。
- DB08：FreightDeals、FreightDealRecords。
- DB13：FileRecords、SystemConfigurations、AuditLogs。

不得重新编号，不得擅自新增或删除表。

**基线状态（2026-12-29 核验）：**

- R3.1 建库脚本已在 SQL Server 2025 实际执行成功：25 张表、主键 25、外键 56（全部 NO ACTION）、CHECK 72、UQ 30、过滤唯一索引 5、复合外键 3、ROWVERSION 11 张表。核验脚本 `02_建库后结构核验.sql` 全部通过。
- 已修复脚本缺陷 DDL-001：开头补充 `SET QUOTED_IDENTIFIER ON;` 与 `SET ANSI_NULLS ON;`（否则过滤唯一索引在 sqlcmd/ODBC 默认设置下执行失败）。
- 本地保留验证库 `CityRelay_R31_Verify`，可复查，可随时删除。
- 任何对 R3.1 脚本的修订都必须按 AGENTS.md 要求提供修改原因、业务影响、兼容性、迁移与回滚方案。

## 五、技术栈

后端：C# / .NET 10 / ASP.NET Core Web API / EF Core 10.0.16（Microsoft.EntityFrameworkCore.SqlServer）。

前端：Vue 3 / TypeScript / Element Plus / Pinia / Vue Router（前端工程暂未纳入本仓库）。

架构：前后端分离、模块化单体、Clean Architecture 风格。src 下分 `CityRelay.Domain` / `CityRelay.Application` / `CityRelay.Infrastructure` / `CityRelay.WebApi` / `CityRelay.UnitTests` / `CityRelay.IntegrationTests`。

## 六、OpenSpec 纪律（已通过校验）

- OpenSpec 根目录为 `docs/openspec/`（含 `config.yaml`），CLI 2.2.0。校验命令在该目录执行：`openspec validate --all --strict`，当前 **10/10 通过（8 个基线 spec + 2 个变更），0 失败 0 警告**。
- 基线 spec 格式：`## Purpose` + `## Requirements`，需求为 `### Requirement: REQ-XX-NNN 名称`，每条需求至少一个 `#### Scenario:`（WHEN/THEN/AND）。修改时保持此格式与 REQ 编号。
- 行为或架构变更必须走变更流程：在 `changes/<change-name>/` 建 `proposal.md`、`tasks.md`、`specs/<capability>/spec.md` delta；完成后再归档并入基线，不得直接改写基线规范。

## 七、当前真实进度（截至 2026-12-29）

**已完成：**

1. R3.1 建库脚本实际执行核验通过（含 DDL-001 修复），报告见 `docs/database/06-R3.1建库核验与差异报告.md`。
2. OpenSpec 全量严格校验通过。
3. `dotnet build` 成功；单元测试 11/11 通过；集成测试 3/3 通过（本地 SQL Server 测试库）。
4. 已落地 14/25 张表的实体与 EF Core 配置（DB01/DB03/DB04/DB05）、13 个枚举、授权时间半开区间规则、`DriverVehicleAuthorizationService`（Serializable 事务 + `sp_getapplock`）。

**关键问题 — EF Core 模型与 R3.1 基线存在 262 处结构差异**（明细见核验报告第 5 节），覆盖列名、类型、可空性、索引命名、CHECK 约束与外键。现有集成测试用 `EnsureCreated` 建库，测试通过不代表与基线一致。

**3 处业务语义冲突（CON-001/002/003），必须先由项目负责人确认取舍再动代码：**

1. CON-001 车辆注销：基线用 `VehicleStatus = 3`，代码用 `IsCancelled`（bit）。授权服务读 `vehicle.IsCancelled`，在 R3.1 库上会直接报错。
2. CON-002 授权操作时间：基线 `DriverVehicles` 无 `AuthorizedAt`/`RevocationReason` 列，代码有；"授权必须记录操作时间"是已定业务规则，DDL 层无落点。
3. CON-003 账户状态：基线 `Users.UserStatus`，代码 `AccountStatus`。

处理原则建议：列名/类型/索引/CHECK 差异一律以 R3.1 基线为准修订代码侧；语义冲突先报告、等确认，不得自行改基线。

## 八、接手后的工作顺序

**第一项工作：EF Core 与 R3.1 基线对齐（待 CON-001/002/003 确认后执行）。**

1. 按核验报告第 7 节的 P0 → P1 → P2 顺序逐项修订实体与 Fluent API：列名、varchar/nvarchar、可空性、`UQ_*`/`UX_*` 命名、审核历史表结构、缺失的 `FK_*_Auditor` 等外键。
2. 对齐方式：用临时工程以 `EnsureCreated` 生成模型库，与 `CityRelay_R31_Verify` 逐项比对，差异归零。
3. 同步修正依赖被改列名的服务与测试（至少：`DriverVehicleAuthorizationService`、授权时间规则、单元测试 11 个、集成测试 3 个），全部重跑通过。
4. 复跑 `openspec validate --all --strict` 保持 10/10。

**第二项工作：补齐未实现的 11 张表（DB06–DB08、DB13）实体与配置**，用同一比对方法核验。

**第三项工作：生成初始 EF Core Migration**，在 SQL Server 执行后与 R3.1 建库脚本逐项比对，差异归零才可标记"数据库验证通过"。不得声称未经执行的 Migration 已验证。

**第四项工作：业务开发，严格按序：**

1. 用户与身份认证。2. 后台角色权限。3. 司机管理。4. 车辆管理。5. 货源管理。6. 报价管理。7. 撮合成交记录。8. 文件管理与审计。9. 前后端联调。10. 核心业务测试。

## 九、必须重点保证的业务规则

- 用户可以同时是货主和司机；货主和司机不是后台 RBAC 角色。
- 司机报价必须检查司机和车辆资格。
- 司机使用他人车辆必须有有效授权；授权时间段半开区间 `[StartAt, EndAt)`，不得重叠。
- 货源版本变化必须处理旧报价。
- 报价状态与 IsActive 必须一致；报价历史必须完整；历史序号必须并发安全。
- 报价接受与成交创建必须处于同一事务；同一货源不能重复成交。
- 成交快照不得被后续资料修改覆盖。
- 业务历史不得随意物理删除。

## 十、开发过程中的处理原则

1. 已经明确的方案不要反复询问；普通技术细节优先采用项目既定推荐方案。
2. 不得为了代码方便改变数据库设计；不得擅自扩大一期范围。
3. 发现设计问题时先报告；重大业务取舍（尤其 CON-001/002/003 类冲突）必须等待确认。
4. 修改行为时同步补充自动化测试；未实际运行并检查结果，不得声称构建、测试、Migration 或 OpenSpec 校验成功。
5. 每个阶段输出可核对的文件与测试结果，不得伪造任何验证结论。

## 十一、验证环境备注

- .NET SDK 10.0.400；OpenSpec CLI 2.2.0（在 `docs/` 目录下执行）。
- 本地 SQL Server 2025（localhost,1433）；连接凭据不写入任何文档或仓库文件，通过环境变量或本机配置提供。
- 验证库：`CityRelay_R31_Verify`（R3.1 基线，保留）；`CityRelay_EfModel`（比对用，已清理则按需重建）。
- 集成测试依赖独立测试库与 `.runsettings`，不得指向业务库。

最终目标：

在完整遵守《城际物流平台 V1.0》既定业务范围、OpenSpec 与 R3.1 数据库基线的前提下，先消除 EF Core 与基线的结构偏差，再逐步完成一期信息撮合平台的开发与验证。
