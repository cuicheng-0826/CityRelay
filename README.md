# CityRelay（城际物流平台 V1.0）

面向个人货主与个人司机的货运信息撮合平台。一期只实现"信息撮合"，**成交记录（`FreightDeals`）仅代表撮合达成，不代表运输订单或运输履约**。

核心业务闭环：个人用户注册/登录 → 司机资料及车辆准备 → 货主发布货源 → 平台审核 → 司机浏览有权查看的货源 → 司机报价 → 双方议价 → 货主接受报价 → 生成成交记录。

一期不包含企业组织、运输管理、运输跟踪、GPS、签收、异常处理、消息中心、即时聊天、统一支付、司机结算、理赔、车队调度、拼货、平台抽佣。详见 [docs/project.md](docs/project.md)。

---

## 1. 仓库结构

```text
CityRelay/
├── CityRelay.sln                    # .NET 10 解决方案（6 个项目）
├── README.md                        # 本文件：项目总览与导航
├── docs/                            # 设计、数据库与 OpenSpec 规范文档
│   ├── README.md                    # OpenSpec 基线说明
│   ├── AGENTS.md                    # AI Agent 执行规则
│   ├── project.md                   # 项目定位、范围与技术基线
│   ├── AI_HANDOFF_PROMPT.md         # AI 接手提示词
│   ├── database/                    # R3.1 数据库设计与 SQL 脚本
│   └── openspec/                    # OpenSpec 基线规范、变更与配套文档
└── src/                             # 后端 .NET 代码
    ├── CityRelay.Domain/            # 实体、枚举、领域常量与业务规则
    ├── CityRelay.Application/       # 应用服务接口
    ├── CityRelay.Infrastructure/    # EF Core DbContext、实体配置与服务实现
    ├── CityRelay.WebApi/            # ASP.NET Core Web API 入口
    ├── CityRelay.UnitTests/         # MSTest 单元测试
    └── CityRelay.IntegrationTests/  # MSTest + SQL Server 集成测试
```

---

## 2. 文档导航

`docs/` 分为 **database（数据库设计）** 与 **openspec（行为规范与变更）** 两条主线，两者共同以 R3.1 为数据库基线。

### 2.1 `docs/database/` — R3.1 数据库设计

| 文件 | 用途 |
| --- | --- |
| [README.md](docs/database/README.md) | 25 张表单表设计索引、模块统计与一期边界 |
| [01-数据库总体设计.md](docs/database/01-数据库总体设计.md) | 总体设计原则 |
| [02-数据表字典.md](docs/database/02-数据表字典.md) | 全表字段字典 |
| [03-关系索引与约束.md](docs/database/03-关系索引与约束.md) | 关系、索引与约束定义 |
| [04-事务并发与状态规则.md](docs/database/04-事务并发与状态规则.md) | 事务、并发与状态机规则 |
| [05-待统一复核事项.md](docs/database/05-待统一复核事项.md) | 冻结前待复核与差异清单 |
| [06-R3.1建库核验与差异报告.md](docs/database/06-R3.1建库核验与差异报告.md) | 建库执行与结构核验结果、脚本缺陷修复、EF Core 模型与基线差异清单 |
| [sql/README.md](docs/database/sql/README.md) | 建库脚本执行顺序、前提与未由 DDL 解决的业务规则 |
| [sql/01_城际物流平台_V1.0_完整建库脚本_R3.1.sql](docs/database/sql/01_城际物流平台_V1.0_完整建库脚本_R3.1.sql) | 25 张表完整建库 DDL（非升级脚本，不可重复执行） |
| [sql/02_建库后结构核验.sql](docs/database/sql/02_建库后结构核验.sql) | 建库后表数量、外键删除规则、过滤索引与复合外键核验 |
| `tables/DBxx_*/` | 按模块拆分的 25 张表单表设计文档 |

模块与表数：DB01 用户与身份认证（3）、DB03 角色权限（4）、DB04 司机管理（3）、DB05 车辆管理（4）、DB06 货源管理（4）、DB07 报价管理（2）、DB08 撮合成交记录（2）、DB13 系统基础设施（3），合计 **25 张表**。DB02、DB09–DB12 一期不建表，表号不得重新编号。

> 注意：R3.1 建库脚本已于 2026-12-29 在 SQL Server 2025 隔离库执行并通过结构核验；EF Core 模型尚未与基线对齐、Migration 尚未生成，不得视为"数据库已全面验证通过"。

### 2.2 `docs/openspec/` — OpenSpec 基线、变更与配套文档

- 基线规范：[project.md](docs/openspec/project.md)、[docs/01-项目范围与业务流程.md](docs/openspec/docs/01-项目范围与业务流程.md) 至 [docs/09-AI开发交接指南.md](docs/openspec/docs/09-AI开发交接指南.md)（含技术架构、模块表清单、R3.1 结构基线、约束索引、事务并发、安全规范、已知限制与交接指南）。
- 能力基线 `specs/`（8 项）：`account-and-access`、`role-and-permission`、`driver-and-vehicle`、`freight-publishing`、`quotation-and-negotiation`、`deal-record`、`file-config-audit`、`database-baseline`。
- 变更 `changes/`：
  - [r3-1-initial-implementation](docs/openspec/changes/r3-1-initial-implementation/README.md)：R3.1 基线导入变更。
  - [db05-vehicle-authorization-service](docs/openspec/changes/db05-vehicle-authorization-service/proposal.md)：**当前进行中**，司机车辆授权服务与测试体系完善（含 `design.md`、`tasks.md` 及 spec delta）。

**文档冲突处理**：当不同文档存在冲突时，按 [docs/openspec/docs/09-AI开发交接指南.md](docs/openspec/docs/09-AI开发交接指南.md) 第 3 节优先级处理，并显式列出差异，不得自行隐藏或补造业务规则。

---

## 3. 技术栈与架构

| 层次 | 技术 |
| --- | --- |
| 后端 | C# / .NET 10 / ASP.NET Core Web API / Entity Framework Core 10.0.16 |
| 数据库 | Microsoft SQL Server，单数据库、单一主 DbContext（`CityRelayDbContext`） |
| 测试 | MSTest 3.6.4（UnitTests + IntegrationTests） |
| 前端（规划） | Vue 3 / TypeScript / Element Plus / Pinia / Vue Router（本仓库暂未包含前端工程） |

架构为前后端分离、模块化单体、Clean Architecture 风格，一期不拆分微服务。项目依赖方向：`WebApi → Infrastructure → Application → Domain`（`Infrastructure` 同时直接引用 `Domain`）。

通用工程约定：主键 `BIGINT IDENTITY(1,1)`；时间统一 UTC / `DATETIME2(3)`；金额 `DECIMAL(18,2)`；外键 `ON DELETE NO ACTION`；并发敏感主表使用 `ROWVERSION`，货源业务版本使用 `FreightVersion`；Refresh Token 仅存 Hash，证件等敏感数据加密存储、检索摘要使用带密钥 HMAC；历史表原则上只新增。

---

## 4. 代码现状（对照 R3.1 25 张表）

代码已落地 **14 / 25** 张表的实体与 EF Core Fluent API 配置，其余 11 张表尚未实现：

| 模块 | 表数 | 已落地实体/配置 | 状态 |
| --- | ---: | ---: | --- |
| DB01 用户与身份认证 | 3 | 3 | `User`、`UserIdentity`、`UserSession` |
| DB03 角色权限 | 4 | 4 | `Role`、`Permission`、`UserRole`、`RolePermission` |
| DB04 司机管理 | 3 | 3 | `Driver`、`DriverCertificate`、`DriverAuditRecord` |
| DB05 车辆管理 | 4 | 4 | `Vehicle`、`VehicleCertificate`、`DriverVehicle`、`VehicleAuditRecord` |
| DB06 货源管理 | 4 | 0 | 尚未落地 |
| DB07 报价管理 | 2 | 0 | 尚未落地 |
| DB08 撮合成交记录 | 2 | 0 | 尚未落地 |
| DB13 系统基础设施 | 3 | 0 | 尚未落地 |
| **合计** | **25** | **14** | |

已实现的业务能力：

- **枚举与常量**：13 个业务枚举（`DriverStatus`、`DriverAuditStatus`、`DriverVehicleAuthorizationStatus`、`VehicleType`、`VehicleAuditStatus`、`FreightStatus`、`FreightAuditStatus`、`FreightPricingType`、`FreightLoadingTimeType`、`FreightVisibilityType`、`QuotationStatus`、`QuotationActionType`、`FreightDealStatus`）；`PlatformRoleCodes`、`DomainValidationLimits`。
- **授权时间规则**：`DriverVehicleAuthorizationPeriodRules` 使用半开区间 `[StartAt, EndAt)`，`EndAt = NULL` 表示无预设结束时间，强制 UTC 时间与区间合法性校验。
- **司机车辆授权服务**：`IDriverVehicleAuthorizationService` / `DriverVehicleAuthorizationService` 实现授权创建与撤销，包含司机、车辆、操作人及车主资格校验、授权区间重叠检查；使用 `Serializable` 事务与 SQL Server `sp_getapplock`（锁资源 `DriverVehicle:{driverId}:{vehicleId}`）防止并发冲突。
- **Web API**：`GET /health`、`GET /api/health`，以及 `Program.cs` 中授权服务的 DI 注册；`WeatherForecastController` 为项目模板示例接口。

**尚未实现**：JWT 身份认证与会话管理、后台 RBAC 服务、司机/车辆审核、货源发布与审核、报价与议价、成交记录、文件与审计、EF Core Migration、前端工程。

---

## 5. 构建、运行与验证

环境：.NET SDK **10.0.400**。

```bash
# 编译整个解决方案
dotnet build CityRelay.sln

# 单元测试
dotnet test src/CityRelay.UnitTests/CityRelay.UnitTests.csproj

# 集成测试（需本机 SQL Server，使用 .runsettings 中的测试连接配置）
dotnet test src/CityRelay.IntegrationTests/CityRelay.IntegrationTests.csproj \
  --settings src/CityRelay.IntegrationTests/.runsettings

# 启动 Web API（默认 http://localhost:5237，见 launchSettings.json）
dotnet run --project src/CityRelay.WebApi
```

集成测试通过 `CITYRELAY_TEST_SQLSERVER` 与 `CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1` 两个环境变量启用，每次运行创建独立的 `CityRelay_IntegrationTests_{GUID}` 数据库并在结束时删除。`src/CityRelay.IntegrationTests/.runsettings` 含本地开发连接串且已被 `.gitignore` 忽略，配置真实环境时不要提交敏感凭据。

**本机验证记录（2026-12-29）**：

| 项目 | 结果 |
| --- | --- |
| `dotnet build CityRelay.sln` | 成功，0 警告、0 错误 |
| `CityRelay.UnitTests` | 11 通过 / 0 失败 |
| `CityRelay.IntegrationTests` | 3 通过 / 0 失败（使用本地 SQL Server 测试库） |
| R3.1 建库脚本（SQL Server 2025 隔离库 `CityRelay_R31_Verify`） | 执行成功，25 张表全部创建 |
| `02_建库后结构核验.sql` | 全部通过：25 张表 OK、非 NO ACTION 外键为空、5 个过滤唯一索引与 3 个复合外键命中 |
| `openspec validate --all --strict`（OpenSpec CLI 2.2.0） | 10/10 通过（8 个基线 spec + 2 个 change），0 失败 0 警告 |
| EF Core 模型 vs R3.1 基线比对 | 262 处结构差异，见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md) |

> 建库脚本已实际执行并通过核验，但 EF Core 模型与 R3.1 基线尚未对齐、初始 Migration 尚未生成，因此不得宣称数据库基线已全面验证通过。

---

## 6. 开发约定

1. 行为或架构变更遵循 OpenSpec 工作流：在 `docs/openspec/changes/<change-name>/` 建立 `proposal.md`、`tasks.md`、相关 `specs/<capability>/spec.md` delta，必要时补充 `design.md`；实现与验证完成后再按归档流程并入基线 `specs/`，不得直接改写基线规范。详见 [docs/AGENTS.md](docs/AGENTS.md)。
2. 不得擅自扩大一期范围、修改已确定的 25 张表结构或业务状态编码；不得为代码方便改变数据库设计。
3. 修改行为时同步补充自动化测试；未实际运行并检查结果，不得声称构建、测试、迁移或 OpenSpec 校验成功。
4. OpenSpec 校验方式：在 `docs/` 目录执行 `openspec validate --all --strict`（`docs/` 为 OpenSpec 根，配置见 `docs/openspec/config.yaml`）；基线 spec 须包含 `## Purpose`、`## Requirements`，每条 `### Requirement:` 至少有一个 `#### Scenario:`。

## 7. 待复核与后续工作

- [ ] **P0** 解决 EF Core 与基线的语义冲突：车辆注销（`IsCancelled` vs `VehicleStatus = 3`）、`DriverVehicles.AuthorizedAt` 与 `RevocationReason` 是否补入基线、`Users.AccountStatus` vs `UserStatus`——详见差异报告 CON-001 ~ CON-003，需项目负责人确认。
- [ ] **P1** 按 R3.1 基线修订 14 张表的实体与 Fluent API（列名、类型、可空性、`UQ_*`/`UX_*` 命名、CHECK 约束、外键），使 EF 模型与基线逐项一致。
- [ ] 对照 R3.1 SQL 基线完成 DB05 全量实体与配置复核；其中 `DriverVehicleConfiguration` 中 `CK_DriverVehicles_RevocationFields` 存在重复定义，需确认与数据库约束的一致性。
- [ ] 补齐 DB06–DB08、DB13 共 11 张表的实体与配置，生成并验证初始 EF Core Migration。
- [ ] 实现身份认证、RBAC、审核、货源、报价、成交及文件审计等核心业务与事务/并发测试。
- [ ] 完成 DB05 授权并发场景的集成测试与 OpenSpec 变更归档。
