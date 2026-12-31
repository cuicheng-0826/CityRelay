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
├── docker-compose.yml               # 本地 Docker 编排（cityrelay-web Nginx 反向代理 + cityrelay-api）
├── .env.example                     # 本地部署环境变量模板（.env 不入库）
├── docs/                            # 设计、数据库与 OpenSpec 规范文档
│   ├── README.md                    # OpenSpec 基线说明
│   ├── AGENTS.md                    # AI Agent 执行规则
│   ├── project.md                   # 项目定位、范围与技术基线
│   ├── AI_HANDOFF_PROMPT.md         # AI 接手提示词
│   ├── database/                    # R3.1 数据库设计与 SQL 脚本
│   └── openspec/                    # OpenSpec 基线规范、变更与配套文档
└── src/                             # 后端 .NET 代码与前端工程
    ├── CityRelay.Domain/            # 实体、枚举、领域常量与业务规则
    ├── CityRelay.Application/       # 应用服务接口
    ├── CityRelay.Infrastructure/    # EF Core DbContext、实体配置与服务实现
    ├── CityRelay.WebApi/            # ASP.NET Core Web API 入口
    ├── CityRelay.UnitTests/         # MSTest 单元测试
    ├── CityRelay.IntegrationTests/  # MSTest + SQL Server 集成测试
    └── cityrelay-web/               # 前端工程（Vue 3 + TypeScript + Element Plus + Vite）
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
| [sql/03_EF模型与基线结构比对.sql](docs/database/sql/03_EF模型与基线结构比对.sql) | EF Core 模型库/迁移库与 R3.1 基线库的自动化逐项结构比对 |
| `tables/DBxx_*/` | 按模块拆分的 25 张表单表设计文档 |

模块与表数：DB01 用户与身份认证（3）、DB03 角色权限（4）、DB04 司机管理（3）、DB05 车辆管理（4）、DB06 货源管理（4）、DB07 报价管理（2）、DB08 撮合成交记录（2）、DB13 系统基础设施（3），合计 **25 张表**。DB02、DB09–DB12 一期不建表，表号不得重新编号。

> 注意：R3.1 建库脚本已于 2026-12-29 在 SQL Server 2025 隔离库执行并通过结构核验；EF Core 模型与 R3.1 基线的结构差异已于 2026-12-30 归零，初始 Migration `20261230091620_InitialCreate` 已在 SQL Server 实际执行并与基线逐项比对通过（默认约束命名差异为经确认的已知差异）。结论见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md) 第 11 节。

### 2.2 `docs/openspec/` — OpenSpec 基线、变更与配套文档

- 基线规范：[project.md](docs/openspec/project.md)、[docs/01-项目范围与业务流程.md](docs/openspec/docs/01-项目范围与业务流程.md) 至 [docs/09-AI开发交接指南.md](docs/openspec/docs/09-AI开发交接指南.md)（含技术架构、模块表清单、R3.1 结构基线、约束索引、事务并发、安全规范、已知限制与交接指南）。
- 能力基线 `specs/`（8 项）：`account-and-access`、`role-and-permission`、`driver-and-vehicle`、`freight-publishing`、`quotation-and-negotiation`、`deal-record`、`file-config-audit`、`database-baseline`。
- 变更 `changes/`：
  - [r3-1-initial-implementation](docs/openspec/changes/r3-1-initial-implementation/README.md)：R3.1 基线导入变更。
  - [db05-vehicle-authorization-service](docs/openspec/changes/db05-vehicle-authorization-service/proposal.md)：司机车辆授权服务与测试体系完善（含 `design.md`、`tasks.md` 及 spec delta）。
  - [auth-profile-and-vehicle-audit](docs/openspec/changes/auth-profile-and-vehicle-audit/proposal.md)：JWT 认证管道、用户资料与身份管理、车辆资料审核与枚举统一。
  - [driver-profile-and-certificate](docs/openspec/changes/driver-profile-and-certificate/proposal.md)：司机档案、司机资料审核、司机证件与司机资格判定（含 `design.md`、`tasks.md` 及 spec delta），四项业务语义已确认并固化。
  - [freight-publishing-and-audit](docs/openspec/changes/freight-publishing-and-audit/proposal.md)：货源档案管理、货源资料审核、指定司机名单、货源附件、货源浏览与可见性、货源版本递增与旧报价失效（含 `design.md`、`tasks.md` 及 spec delta）。
  - [quotation-and-negotiation](docs/openspec/changes/quotation-and-negotiation/proposal.md)：**已完成（DB07，2026-12-31）**，司机报价、修改报价金额、货主发起议价、司机还价、司机接受货主议价、接受/拒绝/撤回、报价历史与并发安全序号（含 `design.md`、`tasks.md` 及 spec delta，14 条新增需求）。
  - [deal-record-lifecycle](docs/openspec/changes/deal-record-lifecycle/proposal.md)：**已完成（DB08，2026-12-31）**，接受报价事务补完（成交创建、快照固化、报价推进已成交、其他报价失效、货源改成交）、解除申请、确认解除、拒绝解除、管理员取消、成交历史与并发安全序号（含 `design.md`、`tasks.md` 及 spec delta，12 条新增需求）。
  - [file-config-audit-service](docs/openspec/changes/file-config-audit-service/proposal.md)：**已完成（DB13，2026-12-31）**，文件管理（上传校验与存储隔离、访问授权、删除与引用检查、存储异常标记）、审计日志（写入器、请求上下文、摘要脱敏、只增保护、查询权限与筛选）、系统配置（校验、秘密凭据拦截、RowVersion 并发、权限）及成交审计接入（含 `design.md`、`tasks.md` 及 spec delta，9 条新增需求）。
  - [rbac-permission-enforcement](docs/openspec/changes/rbac-permission-enforcement/proposal.md)：**已完成（DB03，2026-12-31）**，8 个模块级权限码与默认角色映射、四表权限判定链、启动幂等种子与 `Rbac:BootstrapAdminUserIds` 首个管理员、RBAC 管理接口全量（角色/权限/角色权限/用户角色）、三类审核与成交处置改权限码判定、文件/配置/审计接口权限收紧、司机平台侧禁用与恢复正常入口（含 `design.md`、`tasks.md` 及 spec delta，7 条新增需求）。
  - [frontend-web-application](docs/openspec/changes/frontend-web-application/proposal.md)：**已完成（前端首期，2026-12-31）**，`src/cityrelay-web` 前端工程（Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite）、统一 HTTP 封装（令牌注入、401 单飞刷新、统一错误提示、Blob 下载）、认证与路由守卫、按业务身份展示的侧边菜单、核心业务主流程页面（个人资料、司机档案与证件、车辆、货源发布与浏览、报价与议价、成交、文件）、后台管理占位页，并补齐司机审核 `submit`/`history` 两个后端端点（含 `design.md`、`tasks.md` 及 spec delta，8 条新增需求）。
  - [local-docker-deployment](docs/openspec/changes/local-docker-deployment/proposal.md)：**已完成（部署，2026-12-31）**，后端运行镜像 `Dockerfile`（基于 ASP.NET Core 10 运行时、非 root、8080）、前端运行镜像 `src/cityrelay-web/Dockerfile`（`nginx:1.27-alpine`，复制宿主机 `npm run build` 产物 `dist/`）与 `nginx/default.conf`（静态托管、SPA 路由回落、`/api/` 与 `/health` 反向代理到 `cityrelay-api:8080`、上传上限、缓存与 gzip）、根目录 `docker-compose.yml`（`cityrelay-web` 8080:80 + `cityrelay-api` 5237:8080、`.env` 注入连接串与安全密钥、文件存储命名卷、健康检查）、`.env.example`、可配置启动迁移 `Database:ApplyMigrationsOnStartup`（默认关闭，容器内开启并在 RBAC 种子前执行）；完成前后端镜像构建、容器启动与端到端验证（含 `design.md`、`tasks.md` 及 spec delta，8 条新增需求）。
- 已归档变更 `changes/archive/`：
  - [2026-12-31-audit-actor-type-wording](docs/openspec/changes/archive/2026-12-31-audit-actor-type-wording/proposal.md)：审计操作人类型措辞对齐，REQ-INFRA-010 的操作人类型表述统一为全称「平台后台管理员」（2026-12-31 归档，delta 已并入基线 spec）。

**文档冲突处理**：当不同文档存在冲突时，按 [docs/openspec/docs/09-AI开发交接指南.md](docs/openspec/docs/09-AI开发交接指南.md) 第 3 节优先级处理，并显式列出差异，不得自行隐藏或补造业务规则。

---

## 3. 技术栈与架构

| 层次 | 技术 |
| --- | --- |
| 后端 | C# / .NET 10 / ASP.NET Core Web API / Entity Framework Core 10.0.16 |
| 数据库 | Microsoft SQL Server，单数据库、单一主 DbContext（`CityRelayDbContext`） |
| 测试 | MSTest 3.6.4（UnitTests + IntegrationTests） |
| 前端 | Vue 3 / TypeScript / Element Plus / Pinia / Vue Router / Vite（`src/cityrelay-web`，首期已落地） |

架构为前后端分离、模块化单体、Clean Architecture 风格，一期不拆分微服务。项目依赖方向：`WebApi → Infrastructure → Application → Domain`（`Infrastructure` 同时直接引用 `Domain`）。

通用工程约定：主键 `BIGINT IDENTITY(1,1)`；时间统一 UTC / `DATETIME2(3)`；金额 `DECIMAL(18,2)`；外键 `ON DELETE NO ACTION`；并发敏感主表使用 `ROWVERSION`，货源业务版本使用 `FreightVersion`；Refresh Token 仅存 Hash，证件等敏感数据加密存储、检索摘要使用带密钥 HMAC；历史表原则上只新增。

---

## 4. 代码现状（对照 R3.1 25 张表）

代码已落地 **25 / 25** 张表的实体与 EF Core Fluent API 配置（DB01–DB08、DB13），并生成初始 Migration：

| 模块 | 表数 | 已落地实体/配置 | 状态 |
| --- | ---: | ---: | --- |
| DB01 用户与身份认证 | 3 | 3 | `User`、`UserIdentity`、`UserSession` |
| DB03 角色权限 | 4 | 4 | `Role`、`Permission`、`UserRole`、`RolePermission` |
| DB04 司机管理 | 3 | 3 | `Driver`、`DriverCertificate`、`DriverAuditRecord` |
| DB05 车辆管理 | 4 | 4 | `Vehicle`、`VehicleCertificate`、`DriverVehicle`、`VehicleAuditRecord` |
| DB06 货源管理 | 4 | 4 | `Freight`、`FreightTarget`、`FreightAttachment`、`FreightAuditRecord`，业务服务已实现 |
| DB07 报价管理 | 2 | 2 | 实体与配置已落地，业务服务已实现 |
| DB08 撮合成交记录 | 2 | 2 | `FreightDeal`、`FreightDealRecord`，业务服务已实现 |
| DB13 系统基础设施 | 3 | 3 | `FileRecord`、`SystemConfiguration`、`AuditLog`，业务服务已实现 |
| **合计** | **25** | **25** | |

已实现的业务能力：

- **枚举与常量**：`src/CityRelay.Domain/Enums/` 下 30 个业务枚举，其中 28 个以 `byte` 为底层类型，库结构仍为 `TINYINT`/`BIT` 不变；2026-12-30 补建 12 个：账户状态、后台角色状态、司机证件类型与状态、车辆授权类型、报价操作人类型、文件存储提供方、文件分类、文件状态、审核动作、审核操作人类型、审计操作结果；2026-12-31 随 DB07 将 `QuotationStatus`、`QuotationActionType` 一并枚举化，随 DB08 将 `FreightDealStatus` 枚举化并新建 `FreightDealActionType`。仍有 2 个为 `int` 底层、靠 `.HasConversion<byte>()` 落库：`VehicleAuditStatus`、`VehicleType`。`PlatformRoleCodes` 与 `DomainValidationLimits` 已在 DB13 阶段接入业务代码（`PlatformRoleAuthorization` 判定后台角色，报价议价轮次与车辆类型编码校验引用 `DomainValidationLimits`）；同目录新增 `AuditLogCodes`（审计模块、动作与资源类型编码常量）；RBAC 阶段新增 `PlatformPermissionCodes`（8 个模块级权限码）与 `RbacRules`（角色/权限编码规范化、默认权限与默认角色映射）。
- **用户与身份认证**：`AuthService`（注册/登录/Refresh Token 轮换/重放防护/退出/撤销/过期）+ `SecurityCryptoService`（HMAC-SHA256 检索摘要、AES-256-GCM 加密、SHA-256 Token 哈希、HS256 JWT 签发）+ `AuthController`。
- **认证管道**：JWT Bearer 认证/授权中间件已接入 `Program.cs`（校验参数与签发参数同源于 `JwtTokenValidationFactory`，限定 HS256）；默认授权策略要求已认证用户，注册/登录/刷新/健康检查显式匿名；`AccountStatusMiddleware` 使禁用或注销账户的既有令牌立即失效。
- **授权时间规则**：`DriverVehicleAuthorizationPeriodRules` 使用半开区间 `[StartAt, EndAt)`，`EndAt = NULL` 表示无预设结束时间，强制 UTC 时间与区间合法性校验。
- **司机车辆授权服务**：`IDriverVehicleAuthorizationService` / `DriverVehicleAuthorizationService` 实现授权创建与撤销，包含司机、车辆、操作人及车主资格校验、授权区间重叠检查；使用 `Serializable` 事务与 SQL Server `sp_getapplock`（锁资源 `DriverVehicle:{driverId}:{vehicleId}`）防止并发冲突。
- **车辆管理**：`VehicleManagementService`（创建/查询/修改/禁用/注销，基于 `VehicleStatus`）与 `VehicleCertificateService`（证件版本管理、`IsCurrent` 版本、审核状态流转、RowVersion 并发保护）。
- **车辆资料审核**：`IVehicleAuditService` / `VehicleAuditService` 已实现提交审核、通过、拒绝、待审核分页与审核历史；车辆状态更新与审核历史新增同事务提交，提交与审核均以 `RowVersion` 做并发检查。**审核操作与待审核列表按 `VEHICLE_AUDIT` 权限码判定**（RBAC），无权限写入 `ACCESS_DENIED` 失败审计并拒绝。
- **EF Core Migration**：初始 Migration `20261230091620_InitialCreate` 已按对齐后的模型重新生成（25 张表，快照与当前模型一致），并已在 SQL Server 实际执行验证，与 R3.1 基线逐项比对差异归零。
- **用户资料与登录身份**：`IUserProfileService` / `UserProfileService` 实现资料查询与修改、登录身份绑定与解绑（至少保留一个身份）、账户注销（撤销全部会话但保留身份绑定，避免同一身份重复注册账户）。
- **司机档案管理**：`IDriverManagementService` / `DriverManagementService` 实现建立档案（同一用户唯一档案、生成唯一 `DriverNo`）、查询本人档案、修改资料（强制重置审核状态为未提交并清除审核痕迹）、业务状态变更，写操作使用 `RowVersion` 乐观并发。**状态变更权限归属（已确认）**：用户侧自助入口只允许本人注销，禁用与恢复正常属于平台侧动作，自助接口直接拒绝；注销前校验该司机名下不存在未结束的车辆授权。**平台侧状态入口**：`ChangeStatusByPlatformAsync`（`PUT api/drivers/{driverId}/platform-status`）仅支持禁用与恢复正常，要求 `DRIVER_AUDIT` 权限、校验 `RowVersion`，成功写 `DRIVER_STATUS_CHANGE` 审计。
- **司机资料审核**：`IDriverAuditService` / `DriverAuditService` 实现提交审核、通过、拒绝、待审核分页与审核历史；司机状态更新与 `DriverAuditRecords` 新增同事务提交，重新提交使用独立的 `Resubmitted` 动作。**审核操作与待审核列表按 `DRIVER_AUDIT` 权限码判定**（RBAC），司机证件审核同用该权限码；无权限写入 `ACCESS_DENIED` 失败审计并拒绝。
- **司机证件管理**：`IDriverCertificateService` / `DriverCertificateService` 实现证件新增、修改、换发新版本、提交审核、通过、拒绝与版本列表查询；证件号码以 AES-256-GCM 密文保存并附带密钥 HMAC-SHA256 摘要用于查重，明文不落库；换发保留旧版本且不改写其审核结果；证件正反面附件为选填，提交附件时校验文件存在、分类、状态与归属；证件审核按 `DRIVER_AUDIT` 权限码判定。
- **司机资格判定**：`IDriverQualificationService` / `DriverQualificationService` 输出司机报价资格结论与逐项依据（账户状态、档案存在性、司机状态、审核状态、必要证件）；未审核、已拒绝与已过期的证件一律不参与判定（规则见 `DriverQualificationRules`）。**一期必备证件（已确认）为身份证 + 驾驶证**，从业资格证非必备项，系统仍支持其管理与审核。
- **货源档案管理**：`IFreightManagementService` / `FreightManagementService` 实现发布货源（唯一 `FreightNo`、初始版本 1、状态草稿）、查询本人货源与分页、修改货源、货源业务状态变更（暂停、恢复、下架、置过期）；起点地址、终点地址、装货电话、卸货电话以 AES-256-GCM 密文存储；修改采用全量替换语义，敏感字段未携带时保留原值；修改后强制重置审核状态为未提交。装货时间类型、定价模式、货源可见范围为必填枚举，服务层在写库前校验取值合法性（基线 `CHECK` 约束只接受 1–3）。
- **货源资料审核**：`IFreightAuditService` / `FreightAuditService` 实现提交审核、通过、拒绝、待审核分页与审核历史；拒绝强制校验审核意见非空；重新提交使用独立的 `Resubmitted` 动作；审核记录留存动作发生时的货源版本。**审核操作与待审核列表按 `FREIGHT_AUDIT` 权限码判定**（RBAC），无权限写入 `ACCESS_DENIED` 失败审计并拒绝。
- **指定司机名单**：`IFreightTargetService` / `FreightTargetService` 实现添加、移除与查询指定司机；公开可见的货源拒绝维护名单；司机不存在或已注销时拒绝添加；同一司机不可重复添加；指定司机模式下名单为空时拒绝提交审核。
- **货源附件**：`IFreightAttachmentService` / `FreightAttachmentService` 实现添加、移除与查询货源附件；校验文件存在、文件分类、文件状态、文件归属与货源归属；同一货源不可重复关联同一文件；移除附件只解关联，不删除文件本体。
- **货源浏览与可见性**：`IFreightBrowseService` / `FreightBrowseService` 实现货源分页浏览（仅招募中、审核通过、未过期）与货源详情；公开、指定司机、公开并指定司机优先三种可见范围均已实现，指定司机名单内的货源优先排序；发布人可见全部敏感信息，司机仅可见起点地址与装货联系电话，终点地址与卸货联系电话对司机恒为 `null`。
- **货源版本与旧报价失效**：修改影响报价条件的字段时递增 `FreightVersion`，并在同一事务内将旧版本未完成报价（待货主确认、议价中）置为失效并写入报价历史。`FreightVersion` 属于唯一键 `UQ_Freights_DealMatch` 且被成交复合外键引用，EF Core 变更跟踪禁止修改键属性，因此版本递增改用带 `RowVersion` 谓词的 `ExecuteUpdate` 实现；`RowVersion` 仅作乐观并发令牌，不替代业务版本。
- **报价与议价**：`IQuotationManagementService` / `QuotationManagementService` 实现司机提交报价、修改报价金额、货主发起议价、司机还价、司机接受货主议价金额、货主接受、货主拒绝、司机撤回；提交报价时校验司机资格（复用 `IDriverQualificationService`）、车辆状态与审核、司机车辆授权（`IDriverVehicleAuthorizationService.HasActiveAuthorizationAsync`）、货源状态/审核/有效期/可见性（指定司机名单）；金额按货源定价模式校验（固定价格必须等于预期价格，自由报价与固定可议价仅要求大于零），币种必须与货源一致。
- **报价历史**：`IQuotationRecordService` / `QuotationRecordService` 实现报价历史查询；`QuotationRecordWriter` 统一负责历史写入，**通过 `UPDLOCK, ROWLOCK` 锁定报价主记录分配序号**，不使用基线 spec REQ-QUOTATION-014 禁止的无锁 `MAX(SequenceNumber)+1`；货源版本变更失效旧报价的路径已改用该写入器。
- **报价状态机**：`QuotationRules` 集中定义状态流转、待处理名额标识与 `IsActive` 的一致性、金额与币种校验、议价轮次语义；`QuotationStatus` 与 `QuotationActionType` 已改为 `: byte` 底层。
- **成交创建（撮合成交）**：货主接受报价时，`QuotationManagementService.AcceptAsync` 在同一事务内完成：按「货源行 → 报价行」顺序加锁（`UPDLOCK, ROWLOCK`）、报价 1/2 → 已接受（3）并写报价历史、创建 `FreightDeals` 并固化货源与车辆快照（地址密文按值复制）、写入成交首条历史（序号 1）、报价推进为已成交（7）并写系统成交历史、失效同货源其他未完成报价（逐条写报价历史）、货源状态改为已成交（7）；唯一约束冲突（2601/2627）转换为可读业务错误。
- **成交解除与取消**：`IFreightDealService` / `FreightDealService` 实现解除申请（货源发布人或成交司机任一方，原因必填）、确认解除与拒绝解除（平台后台管理员，原因必填）、管理员取消（状态 1 或 2 均可）；三处关闭字段与解除申请字段的一致性遵循 `CK_FreightDeals_CloseFields`（拒绝解除与终态均清空申请字段，历史只增不删）；解除或取消后货源保持已成交，不自动重新开放。**平台处置按 `DEAL_MANAGE` 权限码判定**（RBAC），无权限写入 `ACCESS_DENIED` 失败审计并拒绝。
- **成交历史与查询**：`FreightDealWriter` 统一负责成交历史写入，**通过 `UPDLOCK, ROWLOCK` 锁定成交主记录分配序号**，不使用无锁 `MAX+1`；`FreightDealRules` 集中定义状态流转、动作映射、终态判定与原因/备注校验；`FreightDealStatus` 改为 `: byte` 底层、新建 `FreightDealActionType`，`FreightDealRecord` 的 `ActionType` / `PreviousDealStatus` / `CurrentDealStatus` 强类型化，EF 模型快照零变化。
- **文件管理（DB13）**：`IFileService` / `FileService` 实现上传、元数据查询、列表分页、内容读取与逻辑删除；`LocalFileStorage`（`IFileStorage` 抽象，本地存储提供方）按 `{分类目录}/{yyyy}/{MM}/{FileNo}{扩展名}` 落盘并拒绝越界路径。上传校验顺序：分类开放判定 → 原始文件名归一化（去路径、拒控制字符、≤255）→ 操作人有效性 → 流式读取限长（`FileStorageOptions.MaxFileSizeBytes`，默认 10 MiB）→ 文件头魔数识别（JPEG/PNG/WebP/PDF，不信任客户端 MIME）→ 分类白名单 → 声明 MIME 一致 → 扩展名匹配；`FileNo = F{yyyyMMddHHmmss}{12 位随机}`，同事务写入元数据、SHA-256 摘要与审计记录，保存失败尽力清理物理文件。访问授权口径为**上传者本人，或持有 `FILE_MANAGE` 权限的后台用户**；下载时状态为已删除或存储异常直接拒绝，物理文件缺失/IO 异常标记 `StorageError` 并写失败审计，成功写 `FILE_DOWNLOAD` 审计。删除前检查 `Users.AvatarFileId`、`DriverCertificates`、`VehicleCertificates`、`FreightAttachments` 引用，存在引用则拒绝；删除他人文件需同时满足**启用 `PLATFORM_ADMIN` 角色且持有 `FILE_MANAGE` 权限**；删除为逻辑删除并尽力删除物理文件。**已确认口径（2026-12-31）：`FileCategory` 1—5 为开放分类、6—9 保留不开放（上传拒绝）；`FileStatus = 3` 为存储异常。**
- **系统配置（DB13）**：`ISystemConfigurationService` / `SystemConfigurationService` 实现创建、修改、详情与分页查询；键名 `^[A-Z][A-Z0-9_]*$`；写入前按键名片段 + 值正则双检测拦截秘密凭据；创建、修改、详情与查询均要求 `SYSTEM_CONFIG_MANAGE` 权限（默认仅 `PLATFORM_ADMIN`，审核员不可查询）；重复键与唯一约束冲突（2601/2627）转为可读错误；修改以 `RowVersion` 乐观并发控制。
- **审计日志（DB13）**：`AuditLogWriter` 提供 `Add()`（随业务变更同一次 `SaveChanges`/事务提交）与 `WriteAsync()`（仅用于无挂起变更的失败审计）；`IRequestContext` 注入 TraceId、ClientIp、UserAgent；`AuditLogRules` 校验操作主体（系统操作 `ActorUserId` 必须为空，非系统必须 >0）、编码与 TraceId 归一化，摘要脱敏并截断至 1000 字符。`CityRelayDbContext` 重写 `SaveChanges`/`SaveChangesAsync`，检测到 `AuditLog` 被修改或删除即抛出 `InvalidOperationException`（只增保护）。`AuditLogService` 查询要求 `AUDIT_LOG_VIEW` 权限，支持模块、动作、资源类型、资源 ID、操作人、操作人类型、操作结果、时间区间等筛选与分页（`CreatedAt DESC, Id DESC`）。成交创建、解除申请、确认解除、拒绝解除、管理员取消已接入审计（关闭 `REQ-DEAL-013` 遗留）。
- **后台 RBAC 权限判定与管理（DB03）**：`PlatformPermissionCodes` 定义 8 个模块级权限码（`VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`SYSTEM_CONFIG_MANAGE`、`AUDIT_LOG_VIEW`、`RBAC_MANAGE`）；`PlatformRoleAuthorization.HasPermissionAsync` 沿 `UserRoles → Roles(启用) → RolePermissions → Permissions(启用且编码匹配)` 判定；`RbacRules` 定义默认角色映射（`PLATFORM_ADMIN` 全部 8 个，`PLATFORM_AUDITOR` 6 个不含系统配置与 RBAC 管理）。`RbacSeeder` 在启动时幂等补齐角色/权限/默认映射（已撤销的默认权限不回填），并可按 `Rbac:BootstrapAdminUserIds`（环境变量 `Rbac__BootstrapAdminUserIds`）授予首个管理员（写系统审计）。`IRbacService` / `RbacService` 实现角色与权限查询/创建/修改/启停、角色权限与用户角色分配/撤销，全部要求 `RBAC_MANAGE`，拒绝写失败审计，角色修改与启停使用 `RowVersion` 并发，成功写操作与审计同事务提交。
- **Web API**：`GET /health`、`GET /api/health`、认证接口、车辆与车辆审核接口、用户资料与身份接口、司机档案/司机审核（含 `POST api/driver-audits/{driverId}/submit` 提交审核与 `GET api/driver-audits/{driverId}/history` 审核历史）/司机证件接口、司机平台侧状态接口（`PUT api/drivers/{driverId}/platform-status`）、货源档案/货源审核/指定司机/货源附件/货源浏览接口、报价提交/改价/议价/还价/接受议价/接受/拒绝/撤回/详情/列表/历史接口、成交详情/按货源查询/成交历史/申请解除/确认解除/拒绝解除/管理员取消接口、文件上传/详情/列表/内容下载/删除接口（`api/files`）、系统配置创建/修改/详情/分页接口（`api/system-configs`）、审计日志查询接口（`api/audit-logs`）、后台角色与权限管理接口（`api/rbac`，14 个端点：角色查询/创建/修改/启停、权限查询/创建/修改/启停、角色权限查询/分配/撤销、用户角色查询/分配/撤销）；`WeatherForecastController` 模板残留已清理。
- **前端工程（首期，2026-12-31）**：`src/cityrelay-web` 采用 Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite。`api/http.ts` 统一封装令牌注入、401 单飞刷新与请求重放、错误消息提取与提示、`silent` 静默请求与携带令牌的 Blob 下载；`api/index.ts` 封装全部业务接口；`types/enums.ts` 与 `types/models.ts` 对齐后端枚举与 DTO；`stores/auth.ts` 管理登录态、用户资料与当前司机档案；路由守卫保护业务页面并保留 `redirect`；`AppLayout` 按业务身份展示入口（建立司机档案后才显示司机证件与货源浏览），后台管理为占位子菜单。已落地页面：登录/注册、工作台（含报价资格逐项判定）、个人资料（昵称、头像、登录身份、注销账户）、司机档案（建档/修改/提交审核/注销/审核历史）、司机证件（新增/修改/换发/提交审核）、车辆列表与详情（新增/修改/状态变更/提交审核/审核历史）、我的货源（分页与暂停/恢复/下架）、货源发布与修改（数值单位配对、装货时间联动、定价联动、UTC 时间转换、`RowVersion`）、货源详情（提交审核/审核历史/收到的报价接受与拒绝与议价/成交记录/附件/指定司机）、货源浏览与详情（筛选分页、按权限展示敏感字段、报价资格提示、提交报价、我的报价）、报价详情（司机侧与货主侧操作、报价历史）、成交详情（成交历史、申请解除）、我的文件（上传/下载/删除）、后台管理占位页与 404。开发环境由 Vite 将 `/api` 与 `/health` 代理到 `http://localhost:5237`，未改动后端 CORS。

**尚未实现**：后台审核、角色权限、系统配置与审计日志的前端页面（当前为占位页）；前端按钮级权限控制（当前按业务身份展示入口，授权由后端执行）；前端单元测试/E2E 测试。

> 2026-12-30 复测：EF Core 模型与 R3.1 基线差异已从 262 处收敛至 **0 处**（表、列、外键、索引、CHECK 全部一致；默认约束命名差异经确认作为已知差异保留）。原 CON-001/002/003 三处语义冲突已全部按基线在代码侧解决。明细见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md) 第 11 节。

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

# 前端（Node.js 22+）：安装依赖、启动开发服务器（默认 http://localhost:5173，/api 代理到 5237）
cd src/cityrelay-web
npm install
npm run dev

# 前端类型检查与生产构建
npm run type-check
npm run build
```

前端开发代理目标可通过环境变量 `CITYRELAY_API_TARGET` 覆盖（默认 `http://localhost:5237`）；后端未开放 CORS，本地 Docker 部署由前端容器内的 Nginx 托管 `dist/` 并反向代理 `/api` 与 `/health`，统一入口 `http://localhost:8080`（见 5.1）。

### 5.1 本地 Docker 部署（前端 Nginx 反向代理 + 后端 API）

前置：Docker Desktop 已启动；本机或宿主机可访问 SQL Server（默认复用本机 1433 端口的 SQL Server 2025 容器 `sql2025`）；已安装 Node.js 22+（用于宿主机构建前端产物）。

```bash
# 1. 准备环境变量（首次）：复制模板并填写连接串、安全密钥
cp .env.example .env

# 2. 发布后端到宿主机 publish/ 目录（镜像只包含运行时与发布产物，不拉取 SDK 镜像）
dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish

# 3. 构建前端产物到 src/cityrelay-web/dist（镜像只包含 Nginx 与 dist/，不拉取 Node 镜像）
cd src/cityrelay-web && npm install && npm run build && cd ../..

# 4. 构建镜像并启动容器（前端 http://localhost:8080 -> 容器 80；后端 5237 -> 容器 8080）
docker-compose build
docker-compose up -d

# 5. 查看状态与日志
docker-compose ps
docker logs cityrelay-api
docker logs cityrelay-web
```

- **统一入口 `http://localhost:8080`**：`cityrelay-web` 的 Nginx 托管 `src/cityrelay-web/dist/`，并将 `/api/` 与 `/health` 反向代理到 `cityrelay-api:8080`；前端 history 路由（如 `/login`、`/vehicles/1`）回落返回 `index.html`；前后端同源，后端未开放 CORS，前端相对路径 `/api` 无需改动。
- **后端直连 `http://localhost:5237`**（容器 8080）保留，用于 Vite 开发代理（`npm run dev`）与接口直连调试。
- **前端镜像**：`src/cityrelay-web/Dockerfile` 基于 `nginx:1.27-alpine`，仅复制 `dist/` 与 `nginx/default.conf`；`src/cityrelay-web/.dockerignore` 白名单只保留 `dist/` 与 `nginx/`；`dist/` 已被前端 `.gitignore` 忽略，不入库。
- **代理与上传**：`client_max_body_size 12m`（后端单文件上限 10 MiB，预留 multipart 开销），超出由 Nginx 返回 `413`；Nginx 使用 Docker 内置 DNS（`127.0.0.11`）解析 `cityrelay-api`，后端容器重建更换 IP 后无需重启前端容器。
- **缓存与压缩**：`/assets/` 带内容哈希长期缓存（`max-age=604800`），入口 `index.html` 禁止强缓存（`no-cache`）；启用 gzip 与基础安全响应头（`X-Content-Type-Options`、`X-Frame-Options`、`Referrer-Policy`）。
- `docker-compose.yml` 通过 `env_file: .env` 注入 `ConnectionStrings__DefaultConnection`、`Security__JwtSigningKey`、`Security__HmacKey`、`Security__EncryptionKey`、`RBAC_BOOTSTRAP_ADMIN_USER_IDS`；`Database__ApplyMigrationsOnStartup=true` 使后端容器启动时先应用 EF Core 迁移、再写入 RBAC 种子。
- 容器以 `Production` 环境运行，安全密钥必须由环境变量提供且不得使用内置默认值；`.env` 与 `publish/` 均已被 `.gitignore` 忽略，不得提交。
- 文件存储挂载命名卷 `cityrelay-files` 到 `/app/file-storage`，容器重建后上传文件仍保留。
- 连接串默认使用 `Server=host.docker.internal,1433`（容器访问宿主机端口）；若使用同一 Docker 网络的 SQL Server 容器，将 `Server` 改为容器名即可。
- 首个平台管理员：先注册用户，取得返回的 `userId` 后写入 `.env` 的 `RBAC_BOOTSTRAP_ADMIN_USER_IDS`，再执行 `docker-compose up -d` 重建容器，种子会为该用户授予 `PLATFORM_ADMIN` 并写入系统审计。

集成测试通过 `CITYRELAY_TEST_SQLSERVER` 与 `CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1` 两个环境变量启用，每次运行创建独立的 `CityRelay_IntegrationTests_{GUID}` 数据库并在结束时删除。`src/CityRelay.IntegrationTests/.runsettings` 含本地开发连接串且已被 `.gitignore` 忽略，配置真实环境时不要提交敏感凭据。

**安全配置（必须通过环境变量或安全配置提供，不得写入仓库文件）**：

| 环境变量 | 说明 |
| --- | --- |
| `Security__JwtSigningKey` | JWT 签名密钥，至少 32 个字符 |
| `Security__HmacKey` | 敏感字段 HMAC-SHA256 密钥，至少 32 个字符 |
| `Security__EncryptionKey` | 敏感字段 AES-256-GCM 加密密钥，至少 32 个字符 |
| `Security__JwtIssuer` / `Security__JwtAudience` | 签发方与接收方，必须与签发端一致 |
| `Security__AccessTokenMinutes` / `Security__RefreshTokenDays` | 访问令牌与刷新令牌有效期 |
| `ConnectionStrings__DefaultConnection` | 业务库连接串 |

非开发环境启动时会校验上述配置：密钥缺失、长度不足或仍使用代码内置的开发默认值都会直接阻止启动（见 `SecurityOptionsValidator`）。

**本机验证记录（2026-12-31 前端容器化与反向代理后最新，12-29/12-30 记录见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md)）**：

| 项目 | 结果 |
| --- | --- |
| `dotnet build CityRelay.sln --no-incremental` | 成功，0 错误、0 警告（2026-12-31 前端容器化阶段复跑） |
| `CityRelay.UnitTests` | **130 通过 / 0 失败 / 0 跳过**（总计 130；须显式传入 `--settings src/CityRelay.IntegrationTests/.runsettings`，否则依赖测试库的 19 项车辆用例会被标记跳过；含报价规则 21 项、成交规则 12 项、文件规则 8 项、系统配置规则 6 项、审计规则 5 项、RBAC 规则 6 项；2026-12-31 前端容器化阶段复跑通过） |
| `CityRelay.IntegrationTests` | **287 通过 / 0 失败 / 0 跳过**（总计 287；本地 SQL Server 独立测试库，覆盖认证链路、车辆、用户资料、司机、货源共 185 项既有用例，报价 25 项、成交 26 项、DB13 文件/系统配置/审计/成交审计 31 项，以及 DB03 RBAC 种子/管理/权限判定 20 项新增用例；2026-12-31 前端容器化阶段复跑通过） |
| 前端 `npx vue-tsc --noEmit -p tsconfig.json`（`src/cityrelay-web`） | 0 错误（2026-12-31 前端容器化阶段复验） |
| 前端 `npm run build`（`src/cityrelay-web`） | 成功（类型检查 + Vite 构建，产物 `dist/`；2026-12-31 前端容器化阶段复跑） |
| 前端开发代理冒烟（后端 http 5237 + Vite 5173） | 首页 200；`/health` 经代理返回后端 `Healthy`；`/api/vehicles`、`/api/rbac/roles` 未认证 401；空登录请求 400 |
| 后端 Docker 镜像构建（`dotnet publish -c Release -o publish` 后 `docker-compose build`） | 成功构建 `cityrelay-api:local`（基于 `mcr.microsoft.com/dotnet/aspnet:10.0`，非 root 用户，8080 端口） |
| 后端容器运行验证（`cityrelay-api`，宿主机 5237 → 容器 8080，`Production` 环境） | 容器 `healthy`；启动日志显示迁移 `20261230091620_InitialCreate` 应用、RBAC 种子写入（2 角色 / 8 权限 / 14 映射）、无种子错误；`GET /health` 200；未认证访问 `/api/vehicles` 与 `/api/rbac/roles` 401；普通用户访问 `/api/rbac/roles` 403；配置 `RBAC_BOOTSTRAP_ADMIN_USER_IDS` 重建后管理员访问 `/api/rbac/roles` 200（返回 `PLATFORM_ADMIN` 与 `PLATFORM_AUDITOR`） |
| 前端 Docker 镜像构建（`npm run build` 后 `docker-compose build cityrelay-web`） | 成功构建 `cityrelay-web:local`（基于 `nginx:1.27-alpine`，仅复制 `dist/` 与 `nginx/default.conf`，暴露 80） |
| 前端容器与反向代理验证（`cityrelay-web`，宿主机 8080 → 容器 80） | 容器 `healthy`；`GET /` 200（`text/html`）；`/login`、`/vehicles/1` 回落 200；`/assets/index-*.js` 200（`application/javascript`、`Cache-Control: max-age=604800`、`Content-Encoding: gzip`、安全响应头齐备）；`GET /health` 经代理 200 `{"status":"Healthy","application":"CityRelay.WebApi"}`；未认证 `/api/vehicles`、`/api/rbac/roles` 401；经代理注册新用户（`userId=4`）后登录 200、携带令牌 `/api/vehicles` 200、普通用户 `/api/rbac/roles` 403；经代理 multipart 上传 PNG 200（文件 `id=1`）、下载 200 内容一致且保留 `Content-Disposition`；13 MB 上传被 Nginx 拒绝 413；`cityrelay-api` 重建后代理仍正常 |
| R3.1 建库脚本（SQL Server 2025 隔离库 `CityRelay_R31_Verify`，12-29） | 执行成功，25 张表全部创建；`02_建库后结构核验.sql` 全部通过 |
| 初始 Migration `20261230091620_InitialCreate`（`CityRelay_Migration_Verify`，12-30） | 脚本实际执行成功；`02_建库后结构核验.sql` 全部通过；与基线逐项比对差异归零 |
| `openspec validate --all --strict`（OpenSpec CLI 2.2.0，在 `docs/openspec` 下执行） | **19/19 通过**（8 个基线 spec + 11 个变更），0 失败；`local-docker-deployment` 含 8 条新增需求（2026-12-31 前端容器化阶段复验） |
| `dotnet ef migrations has-pending-model-changes` | 无待变更（Docker 部署阶段仅新增启动迁移开关与部署文件，无模型/结构变化；2026-12-31 前端容器化阶段复测） |
| EF Core 模型 vs R3.1 基线比对（2026-12-31 DB08 后重建 `CityRelay_EfModel` 复测） | **0 处差异**（TableDiff / ColumnDiff / ForeignKeyDiff / IndexDiff / CheckDiff 全为 0），对象计数两侧一致：25 表 / 354 列 / 56 外键 / 95 索引 / 72 CHECK / 66 默认约束；`02_建库后结构核验.sql` 25 张表全部 OK（DB13、RBAC 与前端阶段模型快照无变化，沿用该复测结论） |

> 结构层面已验证通过：模型库与迁移库均与 R3.1 基线逐项比对差异归零。唯一保留的已知差异是 66 个默认值约束的命名（基线 `DF_Table_Column` vs EF 自动 `DF__Table__Column__hash`，取值语义等价），经确认接受，见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md) 第 11.5 节。目标部署环境仍需按 `docs/database/sql/README.md` 复验。

---

## 6. 开发约定

1. 行为或架构变更遵循 OpenSpec 工作流：在 `docs/openspec/changes/<change-name>/` 建立 `proposal.md`、`tasks.md`、相关 `specs/<capability>/spec.md` delta，必要时补充 `design.md`；实现与验证完成后再按归档流程并入基线 `specs/`，不得直接改写基线规范。详见 [docs/AGENTS.md](docs/AGENTS.md)。
2. 不得擅自扩大一期范围、修改已确定的 25 张表结构或业务状态编码；不得为代码方便改变数据库设计。
3. 修改行为时同步补充自动化测试；未实际运行并检查结果，不得声称构建、测试、迁移或 OpenSpec 校验成功。
4. OpenSpec 校验方式：在 `docs/` 目录执行 `openspec validate --all --strict`（`docs/` 为 OpenSpec 根，配置见 `docs/openspec/config.yaml`）；基线 spec 须包含 `## Purpose`、`## Requirements`，每条 `### Requirement:` 至少有一个 `#### Scenario:`。

## 7. 待复核与后续工作

- [x] **P0** 消除 EF Core 与 R3.1 基线结构差异：外键命名 10 处补显式 `HasConstraintName`；移除 `ForeignKeyIndexConvention` 抑制 24 个 EF 自动外键索引（经确认不修订基线）。模型库与迁移库与基线比对差异归零。
- [x] **P0** 在 SQL Server 执行初始 Migration 并与 R3.1 建库脚本逐项比对，差异归零（`CityRelay_Migration_Verify`）。
- [x] **P1** 在 `Program.cs` 接入 JWT Bearer 认证/授权中间件，校验参数与签发参数同源，限定 HS256；默认授权策略要求已认证用户；`AccountStatusMiddleware` 使禁用/注销账户的既有令牌立即失效。
- [x] **P1** 实现 `IVehicleAuditService`（车辆审核）及其控制器；补建 12 个缺失枚举并与 R3.1 CHECK 约束逐项核对，枚举统一后模型与基线差异仍为 0。
- [x] **P1** 实现登录身份绑定/解绑、用户资料管理与账户注销（撤销全部会话但保留身份绑定）。
- [x] **P1** 实现司机管理：司机档案（建立/查询/修改/状态变更）、司机资料审核（提交/通过/拒绝/待审核分页/审核历史）、司机证件（新增/修改/换发/证件审核/版本查询）、司机资格判定；司机状态枚举化后 EF 模型与基线差异仍为 0。
- [x] **P1** 确认司机模块四项业务语义（一期必备证件为身份证 + 驾驶证；资料修改强制重置审核状态；用户侧仅可自行注销、禁用为平台侧动作；证件正反面附件选填），规范与实现已按确认结论固化，见 [proposal.md](docs/openspec/changes/driver-profile-and-certificate/proposal.md) 第 5 节。
- [x] **P1** 实现货源管理（DB06）：货源档案管理（发布/查询/修改/状态变更）、货源资料审核（提交/通过/拒绝/重新提交/待审核分页/审核历史）、指定司机名单、货源附件、货源浏览与可见性、货源版本递增与旧报价失效；货源模块枚举化后 EF 模型与基线差异仍为 0。
- [x] **P1** 实现报价与议价（DB07）：司机提交报价（资格/授权/货源状态/可见性/金额/币种校验）、修改报价金额、货主发起议价、司机还价、司机接受货主议价金额、货主接受、货主拒绝、司机撤回、报价历史查询；历史序号改为锁定报价主记录分配，消除货源侧的无锁 `MAX+1`；`QuotationStatus` 与 `QuotationActionType` 枚举化后 EF 模型与基线差异仍为 0。
- [x] **P1** 实现撮合成交记录（DB08）：接受报价事务补完（成交创建、快照固化、报价推进已成交、其他报价失效、货源改成交）、解除申请、确认解除、拒绝解除、管理员取消、成交查询与可见性、成交历史并发安全序号；`FreightDealStatus` 枚举化并新建 `FreightDealActionType` 后 EF 模型与基线差异仍为 0。
- [x] 修复 `VehicleCertificateServiceTests.cs` 的 18 个 CS8602 可空警告（改用既有 `GetDatabase()` 辅助方法，未配置 SQL Server 时按 Inconclusive 处理）。
- [x] 清理模板残留 `WeatherForecastController` 与 `WeatherForecast`。
- [x] **P1** 后台 RBAC 角色权限判定与角色权限管理（DB03，2026-12-31）：8 个模块级权限码与默认角色映射（管理员全部、审核员 6 项不含系统配置与 RBAC 管理）；`PlatformRoleAuthorization.HasPermissionAsync` 四表判定链；`RbacSeeder` 启动幂等种子（不回填被撤销映射）与 `Rbac:BootstrapAdminUserIds` 首个管理员（系统审计）；`RbacService` 与 `RbacController` 覆盖角色/权限/角色权限/用户角色查询、创建、修改、启停、分配、撤销（全部要求 `RBAC_MANAGE`、写审计、RowVersion 并发）；车辆/司机/司机证件/货源审核与成交处置改权限码判定并写 `ACCESS_DENIED` 失败审计；文件访问改 `FILE_MANAGE`、文件删除改「管理员角色 + `FILE_MANAGE`」双重条件、系统配置查询收紧为 `SYSTEM_CONFIG_MANAGE`、审计查询要求 `AUDIT_LOG_VIEW`；开放司机禁用与恢复正常平台侧入口（`DRIVER_AUDIT`）；新增单元 6 项、集成 19 项；模型快照零变化。
- [x] **P1** 实现文件管理、系统配置与审计日志（DB13，2026-12-31）：文件上传校验与存储隔离、访问授权、逻辑删除与引用检查、存储异常标记；系统配置校验、秘密凭据拦截与 RowVersion 并发；审计写入器、请求上下文、摘要脱敏、只增保护与查询权限；成交创建与四类状态变更接入审计（`DEAL_CREATE`/`DEAL_CLOSE_REQUEST`/`DEAL_CLOSE_CONFIRM`/`DEAL_CLOSE_REJECT`/`DEAL_ADMIN_CANCEL`，关闭 `REQ-DEAL-013` 遗留）；`PlatformRoleCodes` 与 `DomainValidationLimits` 已接入业务代码；新增单元 19 项、集成 31 项；模型快照零变化。
- [x] **已裁定** `FileRecords.FileCategory` 6—9 与 `FileRecords.FileStatus = 3` 的业务语义（2026-12-31）：**1—5 为开放分类、6—9 保留不开放（上传拒绝，证件细分由 `CertificateType` 表达）；`FileStatus = 3` 为存储异常**（枚举成员由 `Archived` 更名 `StorageError`）。数据库 `CHECK` 约束与列结构不变，表文档已同步。
- [x] **已裁定** `QuotationRecords/FreightDealRecords.OperatorType` 1—4 的业务语义（2026-12-31）：**以代码 `Domain/Enums/OperatorType.cs` 的定义为准 —— 1 司机、2 货主、3 系统、4 平台后台管理员**。原基线表设计文档写「1 货主、2 司机、3 管理员、4 系统」，与代码定义在 1 与 2 的主体上互换；两份基线表设计文档已按裁定结论修订，代码枚举定义与数据库结构（列类型 `TINYINT`、CHECK 约束）均不变，已写入的 `OperatorType.System`（=3）记录语义正确。
- [x] **P1** 前端工程首期（2026-12-31）：`src/cityrelay-web`（Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite）；统一 HTTP 封装（令牌注入、401 单飞刷新与重放、统一错误提示、`silent` 静默请求、携带令牌的 Blob 下载）；认证与路由守卫；按业务身份展示的侧边菜单；核心业务主流程页面（个人资料与登录身份、司机档案与证件、车辆、货源发布与修改/我的货源/货源详情、货源浏览与详情、报价详情与议价、成交详情、我的文件）；后台管理占位页；补齐司机审核 `submit`/`history` 两个后端端点；`vue-tsc` 类型检查 0 错误、`npm run build` 成功；开发代理冒烟通过（首页 200、`/health` 代理 200、未认证接口 401）。
- [x] **P1** 后端本地 Docker 部署（2026-12-31）：`src/CityRelay.WebApi/Dockerfile`（基于 `mcr.microsoft.com/dotnet/aspnet:10.0`，复制宿主机 `dotnet publish -c Release -o publish` 产物，`cityrelay` 非 root 用户，8080 端口）；根目录 `docker-compose.yml`（`cityrelay-api`、`5237:8080`、`env_file: .env`、命名卷 `cityrelay-files`、健康检查、`host.docker.internal:host-gateway`）；`.env.example` 与 `.dockerignore`（白名单仅 `publish/`）；`.env` 与 `publish/` 已忽略；`Program.cs` 新增 `Database:ApplyMigrationsOnStartup`（默认关闭，开启时在 RBAC 种子前执行迁移、失败终止启动）；容器实测迁移与种子成功、`/health` 200、未认证 401、普通用户 403、bootstrap 管理员访问 `/api/rbac/roles` 200；后端全量回归 130/130 与 287/287 通过。
- [x] **P1** 前端容器化与 Nginx 反向代理（2026-12-31）：`src/cityrelay-web/Dockerfile`（`nginx:1.27-alpine`，复制宿主机 `npm run build` 产物 `dist/` 与 `nginx/default.conf`，暴露 80）；`src/cityrelay-web/nginx/default.conf`（静态托管、SPA history 路由回落、`/api/` 与 `/health` 反向代理到 `cityrelay-api:8080`、Docker 内置 DNS（`127.0.0.11`）动态解析、`client_max_body_size 12m`、`/assets/` 长缓存与 `index.html` 不缓存、gzip、基础安全响应头）；`src/cityrelay-web/.dockerignore`（白名单 `dist/` 与 `nginx/`）；`docker-compose.yml` 新增 `cityrelay-web`（`8080:80`，依赖后端健康，wget 健康检查），保留后端 `5237:8080`；自测：首页与路由回落 200、静态资源缓存/压缩/安全头、`/health` 代理 200、未认证 401、经代理注册登录 200、普通用户 403、经代理 multipart 上传下载一致、13 MB 上传 413；后端全量回归 130/287 通过。
- [ ] 后台管理前端页面：审核管理（车辆/司机/货源审核）、角色权限管理、系统配置、审计日志（当前为占位页）。
- [ ] 前端按钮级权限控制：需后端提供当前用户权限码查询接口（当前仅按业务身份展示入口，授权由后端执行）。
- [ ] 前端单元测试 / E2E 测试与 ESLint、Prettier 工具链。
- [ ] compose 内置 SQL Server 服务、镜像仓库与 CI 流水线、HTTPS/TLS 终止（前端容器化与反向代理已完成）。
- [ ] **待确认** `Freights.WeightUnit`、`VolumeUnit`、`QuantityUnit` 字典取值（前端暂按常见约定：吨/千克、立方米/升、件/托/箱 展示）。
- [ ] 完成 OpenSpec 变更归档（`r3-1`、`db05`、`auth-profile-and-vehicle-audit`、`driver-profile-and-certificate`、`freight-publishing-and-audit`、`quotation-and-negotiation`、`deal-record-lifecycle`、`file-config-audit-service`、`rbac-permission-enforcement`、`frontend-web-application`）。
