# 实施任务清单

## 任务说明

本任务清单用于指导城际物流平台 V1.0 一期的实际开发。

数据库基线版本：R3.1。

任务必须按照依赖关系推进。未完成前置任务，不得直接进入依赖该任务的开发阶段。

任务状态：

- [ ] 未开始
- [x] 已完成

本文件中的任务初始状态均为未开始。不得将设计阶段已生成的文件误标为运行验证已通过。

> 状态更新（2026-12-30 二次）：以下勾选均以真实代码与实际执行的构建/测试结果为准，证据见各阶段批注与文末进度记录。EF Core 模型与 R3.1 基线结构差异已归零（表/列/外键/索引/CHECK 全部一致），初始 Migration `20261230091620_InitialCreate` 已在 SQL Server 实际执行并与基线逐项比对通过；唯一保留的已知差异为 66 个默认值约束命名（经确认接受）。明细见 `docs/database/06-R3.1建库核验与差异报告.md` 第 11 节。

---

## 阶段一：项目环境与数据库基线核验

### 1.1 项目环境准备

> 2026-12-29：后端解决方案与 4 个项目已建成（`CityRelay.sln`，.NET 10，EF Core 10.0.16 + Microsoft.EntityFrameworkCore.SqlServer）；前端工程尚未创建。

- [x] 创建后端解决方案。
- [x] 创建 Domain 项目。
- [x] 创建 Application 项目。
- [x] 创建 Infrastructure 项目。
- [x] 创建 WebApi 项目。
- [x] 配置项目引用关系。
- [x] 配置 .NET 10。
- [x] 配置 EF Core 和 SQL Server Provider。
- [ ] 创建前端 Vue 3 项目。
- [ ] 配置 TypeScript。
- [ ] 配置 Element Plus。
- [ ] 配置 Pinia。
- [ ] 配置 Vue Router。
- [ ] 建立统一代码格式和命名规范（命名约定已见于 AGENTS.md/README，尚无 .editorconfig 等工程化配置）。

### 1.2 R3.1 数据库核验

> 2026-12-29：通过 R3.1 脚本实际执行、`02_建库后结构核验.sql` 全部通过、以及 EF Core 模型自动化逐项比对完成核对，证据见 `docs/database/06-R3.1建库核验与差异报告.md`（262 处差异）。「处理并确认所有结构差异」未完成。

- [x] 读取 R3.1 SQL Server 完整建库脚本。
- [x] 核对 25 张表的数量和名称。
- [x] 核对全部字段名称。
- [x] 核对全部字段数据类型。
- [x] 核对字段长度和数值精度。
- [x] 核对字段可空性。
- [x] 核对字段默认值。
- [x] 核对全部主键。
- [x] 核对全部外键。
- [x] 核对全部唯一约束。
- [x] 核对全部过滤唯一索引。
- [x] 核对全部普通索引。
- [x] 核对全部 CHECK 约束。
- [x] 核对全部复合外键。
- [x] 核对 ROWVERSION 字段。
- [x] 形成 SQL 与 OpenSpec 差异报告（06 报告，比对对象为 EF Core 模型与 R3.1 基线）。
- [x] 处理并确认所有结构差异（2026-12-30：外键命名 10 处补显式 `HasConstraintName`；移除 `ForeignKeyIndexConvention` 抑制 24 个 EF 自动外键索引，经确认不修订基线；模型库与迁移库与基线比对差异归零。默认约束命名差异经确认作为已知差异保留）。

### 1.3 SQL Server 实际执行

> 2026-12-29：隔离验证库 `CityRelay_R31_Verify` 建成并保留；执行中发现并修复脚本缺陷 DDL-001（缺 `SET QUOTED_IDENTIFIER ON`），执行输出与核验结果已固化在 06 报告。

- [x] 创建独立测试数据库。
- [x] 执行 R3.1 完整建库脚本。
- [x] 执行建库后结构核验 SQL。
- [x] 检查数据库对象创建结果。
- [x] 检查索引和约束创建结果。
- [x] 保存执行日志（06 报告第 3、4 节）。
- [x] 保存结构核验结果（06 报告第 3、9 节）。

验收条件：

- 25 张表全部创建成功。
- 外键和索引全部符合基线。
- CHECK 约束能够正常执行。
- 数据库结构核验无未解决差异。

---

## 阶段二：EF Core 数据层建设

### 2.1 统一枚举

> 2026-12-30：已建 16 个枚举（新增 VehicleStatus、VehicleCertificateType、VehicleCertificateStatus）。司机/车辆证件类型仅建了车辆侧；车辆授权类型仍为裸 `byte` 字段。账户状态、后台角色状态、司机证件类型、车辆授权类型、报价操作人类型、文件状态和分类、审计操作类型枚举未建。枚举值与 R3.1 CHECK 的一致性检查未执行（CHECK 表达式级差异已归零，枚举映射一致性未专项核对）。

- [ ] 定义账户状态枚举。
- [ ] 定义后台角色状态枚举。
- [x] 定义司机状态枚举。
- [x] 定义司机审核状态枚举。
- [ ] 定义司机证件类型枚举。
- [x] 定义车辆状态枚举（2026-12-30：CON-001 已按基线解决，`VehicleStatus` 枚举 1/2/3）。
- [x] 定义车辆审核状态枚举。
- [x] 定义车辆类型枚举。
- [x] 定义车辆证件类型枚举。
- [ ] 定义车辆授权类型枚举。
- [x] 定义车辆授权状态枚举。
- [x] 定义货源状态枚举。
- [x] 定义货源审核状态枚举。
- [x] 定义货源可见性枚举。
- [x] 定义货源定价方式枚举。
- [x] 定义装货时间类型枚举。
- [x] 定义报价状态枚举。
- [x] 定义报价操作类型枚举。
- [ ] 定义报价操作人类型枚举。
- [x] 定义成交状态枚举。
- [ ] 定义文件状态和分类枚举。
- [ ] 定义审计操作类型枚举。
- [ ] 检查所有枚举值与 R3.1 SQL CHECK 约束一致。

### 2.2 Entity 实体

> 2026-12-29：25 个实体类全部创建于 `CityRelay.Domain/Entities/`，构建通过；字段与基线的一致性存在 262 处差异待对齐。

- [x] 创建 Users。
- [x] 创建 UserIdentities。
- [x] 创建 UserSessions。
- [x] 创建 Roles。
- [x] 创建 Permissions。
- [x] 创建 UserRoles。
- [x] 创建 RolePermissions。
- [x] 创建 Drivers。
- [x] 创建 DriverCertificates。
- [x] 创建 DriverAuditRecords。
- [x] 创建 Vehicles。
- [x] 创建 VehicleCertificates。
- [x] 创建 DriverVehicles。
- [x] 创建 VehicleAuditRecords。
- [x] 创建 Freights。
- [x] 创建 FreightTargets。
- [x] 创建 FreightAttachments。
- [x] 创建 FreightAuditRecords。
- [x] 创建 Quotations。
- [x] 创建 QuotationRecords。
- [x] 创建 FreightDeals。
- [x] 创建 FreightDealRecords。
- [x] 创建 FileRecords。
- [x] 创建 SystemConfigurations。
- [x] 创建 AuditLogs。

### 2.3 Fluent API

> 2026-12-29：25 个 `IEntityTypeConfiguration` 全部创建于 `CityRelay.Infrastructure/Persistence/Configurations/`。

- [x] 创建 UsersConfiguration。
- [x] 创建 UserIdentitiesConfiguration。
- [x] 创建 UserSessionsConfiguration。
- [x] 创建 RolesConfiguration。
- [x] 创建 PermissionsConfiguration。
- [x] 创建 UserRolesConfiguration。
- [x] 创建 RolePermissionsConfiguration。
- [x] 创建 DriversConfiguration。
- [x] 创建 DriverCertificatesConfiguration。
- [x] 创建 DriverAuditRecordsConfiguration。
- [x] 创建 VehiclesConfiguration。
- [x] 创建 VehicleCertificatesConfiguration。
- [x] 创建 DriverVehiclesConfiguration。
- [x] 创建 VehicleAuditRecordsConfiguration。
- [x] 创建 FreightsConfiguration。
- [x] 创建 FreightTargetsConfiguration。
- [x] 创建 FreightAttachmentsConfiguration。
- [x] 创建 FreightAuditRecordsConfiguration。
- [x] 创建 QuotationsConfiguration。
- [x] 创建 QuotationRecordsConfiguration。
- [x] 创建 FreightDealsConfiguration。
- [x] 创建 FreightDealRecordsConfiguration。
- [x] 创建 FileRecordsConfiguration。
- [x] 创建 SystemConfigurationsConfiguration。
- [x] 创建 AuditLogsConfiguration。

### 2.4 DbContext

> 2026-12-29：`CityRelayDbContext`（实际命名，非任务名 LogisticsDbContext）注册 25 个 DbSet，`ApplyConfigurationsFromAssembly` 加载全部配置类；迁移可生成 25 张表。与基线的差异仍待对齐。

- [x] 创建 LogisticsDbContext（实际命名 `CityRelayDbContext`）。
- [x] 注册全部实体配置。
- [x] 配置全部实体关系。
- [x] 配置自关联关系（UserSessions.ReplacedBySessionId 等）。
- [x] 配置循环引用关系（`FK_Users_AvatarFile` 已按基线显式命名，比对无差异）。
- [x] 配置复合外键（EF 侧存在 VehicleAuditRecords/VehicleCertificates 等复合外键，见 06 报告 5.2）。
- [x] 配置过滤唯一索引（如 `UX_Vehicles_PlateNumberNormalized_Active`，过滤条件与基线不同，见 CON-001）。
- [x] 配置 CHECK 约束（约束名与基线不一致，见 06 报告 5.2）。
- [x] 配置 ROWVERSION（配置范围与基线的 11 张表不一致，见 06 报告 5.4）。
- [ ] 配置统一 UTC 时间字段处理（当前为应用层手工 `DateTime.UtcNow`，无统一机制）。
- [ ] 配置统一 UpdatedAt 更新策略（当前为应用层手工赋值，无拦截器）。

### 2.5 EF Core 映射验证

> 2026-12-30：重跑自动化比对（`EnsureCreated` 模型库 vs `CityRelay_R31_Verify`）：25/25 表、**列级差异 0、CHECK 表达式差异 0**，剩余 44 处为外键命名（20）与 EF 自动外键索引（24）。06 报告的 262 处差异结论已过时，附录已更新。

- [x] 检查实体字段与 SQL 字段一致性（列级差异归零）。
- [x] 检查实体类型与 SQL 类型一致性（列级差异归零）。
- [x] 检查字段长度和精度（列级差异归零）。
- [x] 检查可空性（列级差异归零）。
- [x] 检查关系映射（外键命名差异已消除：10 个外键补显式 `HasConstraintName`，比对差异 0）。
- [x] 检查索引映射（已移除 `ForeignKeyIndexConvention`，24 个自动外键索引不再生成，比对差异 0）。
- [x] 检查 CHECK 映射（表达式级差异归零）。
- [x] 检查复合关系映射（`FK_FreightDeals_QuotationMatch`、`FK_FreightDeals_FreightPublisherVersion` 命名与定义均与基线一致，比对差异 0）。
- [x] 检查 ROWVERSION 映射（列级比对覆盖类型与可空性，11 张表的 ROWVERSION 列与基线一致，差异 0）。
- [ ] 编写 EF Core 模型元数据测试。
- [x] 形成 EF Core 与 R3.1 差异报告（`docs/database/06-R3.1建库核验与差异报告.md`，2026-12-30 复测 44 处）。

验收条件：

- 25 个实体全部完成。
- 25 个配置类全部完成。
- 主 DbContext 能正常构建。
- EF Core 模型与 R3.1 SQL 一致（未达成）。

---

## 阶段三：数据库 Migration

> 2026-12-30（二次）：模型与基线差异归零后已删除旧迁移并重新生成 `20261230091620_InitialCreate`；迁移脚本已在 `CityRelay_Migration_Verify` 实际执行成功，`02_建库后结构核验.sql` 全部通过，与 R3.1 基线逐项比对差异归零。

- [x] 生成初始 Migration（`20261230091620_InitialCreate`）。
- [x] 检查 Migration 创建的表（25 张业务表 + `__EFMigrationsHistory`）。
- [x] 检查 Migration 创建的字段（列级比对差异 0）。
- [x] 检查 Migration 创建的外键（56 个，命名与删除策略差异 0）。
- [x] 检查 Migration 创建的索引（95 个，差异 0）。
- [x] 检查 Migration 创建的 CHECK（72 个，表达式差异 0）。
- [x] 检查 Migration 中的复合外键（3 个全部命中）。
- [x] 检查 Migration 中的过滤唯一索引（5 个全部命中）。
- [x] 执行 Migration 到 SQL Server（`CityRelay_Migration_Verify`，执行成功）。
- [x] 执行数据库结构核验（`02_建库后结构核验.sql` 全部通过）。
- [x] 对比原始 R3.1 SQL 建库结果（`03_EF模型与基线结构比对.sql`，差异归零）。
- [x] 记录 Migration 差异（06 报告第 11 节）。
- [x] 修复映射问题（外键命名与自动外键索引）。
- [ ] 完成数据库层集成测试（现有 56 个集成测试基于 `EnsureCreated`；Migration 专用集成测试未编写）。

验收条件：

Migration 创建的数据库结构与 R3.1 基线一致。

---

## 阶段四：用户与身份认证

> 2026-12-29：`AuthService`（注册/登录/刷新/退出）+ `SecurityCryptoService`（HMAC-SHA256、AES-256-GCM、SHA-256 Token 哈希、HS256 JWT 签发）已实现并接入 `AuthController`；集成测试覆盖注册、重复注册拦截、登录、轮换、重放拒绝、单会话退出后拒绝刷新、禁用账户拒绝登录。注意：JWT 仅签发，`Program.cs` 尚未接入 JWT Bearer 认证/授权中间件。

### 4.1 用户账户

- [x] 实现用户注册。
- [x] 实现用户登录。
- [ ] 实现用户资料查询。
- [ ] 实现用户资料修改。
- [ ] 实现用户账户状态管理（登录/刷新时已有状态校验，管理功能未实现）。
- [ ] 实现用户注销规则。

### 4.2 身份凭证

- [x] 实现登录身份创建。
- [x] 实现身份唯一性校验（ProviderCode+Scope+HMAC 查重，Serializable 事务）。
- [x] 实现敏感身份信息加密（AES-256-GCM）。
- [x] 实现 HMAC 摘要生成。
- [ ] 实现身份凭证绑定（当前仅注册时随新用户创建，向既有用户绑定身份的流程未实现）。
- [ ] 实现身份凭证解绑规则。

### 4.3 Token 与会话

- [x] 实现 JWT Access Token（HS256 自实现签发）。
- [x] 实现 Refresh Token。
- [x] 实现 Refresh Token Hash 存储（SHA-256）。
- [x] 实现 Token 刷新。
- [x] 实现 Token 轮换（ReplacedBySessionId 链）。
- [x] 实现旧 Token 重放检测。
- [x] 实现主动退出。
- [x] 实现会话撤销（单会话与 RevokeAllSessions）。
- [x] 实现会话过期处理（刷新时校验 ExpiresAt）。

验收条件：

用户可以安全注册、登录、刷新令牌和退出（服务层达成；接口层认证中间件未接入）。

---

## 阶段五：后台角色与权限

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

- [ ] 实现后台角色管理。
- [ ] 实现后台权限管理。
- [ ] 实现用户角色分配。
- [ ] 实现角色权限分配。
- [ ] 实现角色启用和禁用。
- [ ] 实现权限启用和禁用。
- [ ] 实现后台接口授权。
- [ ] 实现资源归属校验。
- [ ] 实现权限变更审计。
- [ ] 验证普通货主和司机不被错误赋予后台角色。

验收条件：

后台权限有效，货主和司机业务身份与后台 RBAC 清晰分离。

---

## 阶段六：司机管理

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

- [ ] 实现司机资料创建。
- [ ] 实现司机资料查询。
- [ ] 实现司机资料修改。
- [ ] 实现司机证件上传。
- [ ] 实现司机证件加密。
- [ ] 实现司机证件版本管理。
- [ ] 实现司机证件审核。
- [ ] 实现司机审核通过。
- [ ] 实现司机审核拒绝。
- [ ] 实现司机审核历史。
- [ ] 实现司机禁用。
- [ ] 实现司机注销。
- [ ] 实现司机报价资格校验。

验收条件：

司机资料、证件、审核状态和报价资格判断符合业务规则。

---

## 阶段七：车辆管理

> 2026-12-30：车辆基础管理（创建/查询/修改/禁用/注销）与证件版本管理已实现并经 30 个单元测试 + 52 个集成测试验证；审核服务仅有 `IVehicleAuditService` 接口定义，无实现，审核相关任务全部未开始。证件"上传"任务因依赖阶段十一文件上传能力保持未勾。CON-001 已按基线解决（`VehicleStatus` + `[VehicleStatus] <> 3` 过滤索引）。

- [x] 实现车辆创建。
- [x] 实现车辆查询。
- [x] 实现车辆修改（RowVersion 并发控制，变更后重置审核状态）。
- [ ] 实现车辆证件上传（证件记录管理已实现，文件上传能力未建）。
- [x] 实现车辆证件版本管理（`VehicleCertificateService.CreateNewVersionAsync` + IsCurrent）。
- [ ] 实现车辆证件审核。
- [ ] 实现车辆审核通过。
- [ ] 实现车辆审核拒绝。
- [ ] 实现车辆审核历史。
- [x] 实现车辆禁用。
- [x] 实现车辆注销（含未结束授权拦截）。
- [ ] 实现司机本人车辆使用关系。
- [x] 实现车主授权司机使用车辆。
- [ ] 实现车主确认授权。
- [x] 实现车辆授权撤销。
- [ ] 实现车辆授权过期。
- [x] 实现授权时间区间重叠校验（半开区间 `[StartAt, EndAt)`，11 个单元测试通过）。
- [x] 实现授权并发保护（Serializable + `sp_getapplock`，并发场景验证未执行）。
- [ ] 实现报价时车辆资格校验。

验收条件：

司机只能使用本人车辆或具有有效授权的车辆报价。

---

## 阶段八：货源管理

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

### 8.1 货源发布

- [ ] 实现货源草稿创建。
- [ ] 实现货源资料修改。
- [ ] 实现货源提交审核。
- [ ] 实现货源标题和货物信息。
- [ ] 实现重量、体积和数量校验。
- [ ] 实现起点和终点信息。
- [ ] 实现装卸信息加密。
- [ ] 实现装货时间规则。
- [ ] 实现车型要求。
- [ ] 实现定价模式。
- [ ] 实现货源可见性设置。
- [ ] 实现指定司机名单。
- [ ] 实现货源附件关联。

### 8.2 货源审核

- [ ] 实现货源审核列表。
- [ ] 实现货源审核通过。
- [ ] 实现货源审核拒绝。
- [ ] 实现货源重新提交。
- [ ] 实现货源审核历史。
- [ ] 实现审核人与权限校验。

### 8.3 货源浏览

- [ ] 实现公开货源列表。
- [ ] 实现货源详情。
- [ ] 实现指定司机可见性。
- [ ] 实现公开并指定司机优先规则。
- [ ] 实现货源状态筛选。
- [ ] 实现货源过期处理。
- [ ] 实现货主本人货源管理。
- [ ] 实现货源敏感信息展示权限。

### 8.4 货源版本

- [ ] 实现 FreightVersion 检查。
- [ ] 实现影响报价条件字段的变更检测。
- [ ] 实现货源版本递增。
- [ ] 实现旧报价失效。
- [ ] 实现报价失效历史。
- [ ] 保证版本更新和报价失效同事务。

验收条件：

货主可以完整发布、审核和管理货源，司机只能看到符合权限的货源。

---

## 阶段九：报价与议价

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

### 9.1 报价提交

- [ ] 实现司机报价提交。
- [ ] 校验货源是否招募中。
- [ ] 校验货源可见性。
- [ ] 校验司机状态。
- [ ] 校验司机审核状态。
- [ ] 校验司机证件。
- [ ] 校验车辆状态。
- [ ] 校验车辆审核状态。
- [ ] 校验车辆证件。
- [ ] 校验车辆授权。
- [ ] 校验定价模式。
- [ ] 校验币种。
- [ ] 校验 FreightVersion。
- [ ] 保存车辆快照。
- [ ] 实现同一司机同一货源有效报价唯一性。

### 9.2 报价管理

- [ ] 实现货主报价列表。
- [ ] 实现报价详情。
- [ ] 实现司机本人报价列表。
- [ ] 实现司机撤回报价。
- [ ] 实现货主拒绝报价。
- [ ] 实现报价失效。
- [ ] 实现报价历史查询。

### 9.3 议价

- [ ] 实现货主发起议价。
- [ ] 实现司机提出新金额。
- [ ] 实现司机接受货主议价金额。
- [ ] 实现议价轮次递增。
- [ ] 实现议价时间记录。
- [ ] 实现议价金额和状态历史。
- [ ] 实现并发安全的历史序号。

验收条件：

报价状态转换正确，议价历史完整，所有报价操作均通过权限和版本检查。

---

## 阶段十：撮合成交记录

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

- [ ] 实现货主接受报价。
- [ ] 实现接受报价权限校验。
- [ ] 实现报价状态校验。
- [ ] 实现货源状态校验。
- [ ] 实现 FreightVersion 校验。
- [ ] 实现司机和车辆资格复核。
- [ ] 实现报价接受事务。
- [ ] 实现 FreightDeals 创建。
- [ ] 实现成交快照。
- [ ] 实现报价最终状态更新。
- [ ] 实现其他报价失效。
- [ ] 实现货源成交状态更新。
- [ ] 实现 FreightDealRecords。
- [ ] 实现成交详情查询。
- [ ] 实现成交解除申请。
- [ ] 实现成交解除处理。
- [ ] 实现解除拒绝后恢复有效状态。
- [ ] 实现成交取消规则。
- [ ] 实现成交历史查询。
- [ ] 验证同一货源只能成交一次。

验收条件：

报价接受与成交创建具备原子性，不产生重复成交，不丢失历史记录。

---

## 阶段十一：文件管理

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

- [ ] 实现文件上传。
- [ ] 实现文件实际类型校验。
- [ ] 实现文件大小校验。
- [ ] 实现文件内容安全检查。
- [ ] 实现文件元数据保存。
- [ ] 实现文件私有存储。
- [ ] 实现文件短期访问地址。
- [ ] 实现文件权限检查。
- [ ] 实现文件业务引用检查。
- [ ] 实现文件删除或逻辑删除规则。
- [ ] 实现头像、证件、货源附件的分类管理。

验收条件：

文件默认私有，不能通过猜测文件地址越权访问。

---

## 阶段十二：系统配置与审计

> 2026-12-29：仅完成实体与配置层，业务服务与接口未开始。

- [ ] 实现系统配置查询。
- [ ] 实现系统配置修改。
- [ ] 实现配置权限检查。
- [ ] 实现配置修改审计。
- [ ] 实现 AuditLogs 写入。
- [ ] 实现关键业务操作审计。
- [ ] 实现审计日志查询。
- [ ] 实现日志敏感数据脱敏。
- [ ] 实现审计日志只新增规则。

验收条件：

关键操作具备可追踪审计记录，日志不泄露敏感信息。

---

## 阶段十三：前端业务页面

> 2026-12-29：前端工程未创建，全部未开始。

### 13.1 用户模块

- [ ] 注册页面。
- [ ] 登录页面。
- [ ] 用户资料页面。
- [ ] 会话退出功能。

### 13.2 司机模块

- [ ] 司机资料页面。
- [ ] 司机证件页面。
- [ ] 司机审核状态页面。
- [ ] 车辆列表页面。
- [ ] 车辆证件页面。
- [ ] 车辆授权页面。

### 13.3 货主模块

- [ ] 货源发布页面。
- [ ] 货源编辑页面。
- [ ] 货源列表页面。
- [ ] 货源详情页面。
- [ ] 货源审核状态页面。
- [ ] 报价列表页面。
- [ ] 报价详情页面。
- [ ] 议价操作页面。
- [ ] 成交记录页面。

### 13.4 司机货源与报价模块

- [ ] 货源浏览页面。
- [ ] 货源详情页面。
- [ ] 报价提交页面。
- [ ] 我的报价页面。
- [ ] 报价历史页面。
- [ ] 成交记录页面。

### 13.5 后台管理

- [ ] 用户管理页面。
- [ ] 司机审核页面。
- [ ] 车辆审核页面。
- [ ] 货源审核页面。
- [ ] 后台角色管理页面。
- [ ] 后台权限管理页面。
- [ ] 审计日志页面。
- [ ] 系统配置页面。

---

## 阶段十四：测试与质量验证

### 14.1 单元测试

> 2026-12-30：单元测试 30/30 通过（配置 SQL Server 测试库后实测；未配置时 19 个车辆管理测试按 Inconclusive 跳过）。完整重建 0 警告 0 错误。

- [ ] 账户规则测试。
- [ ] 身份凭证规则测试。
- [ ] 司机资格测试。
- [x] 车辆授权测试（`DriverVehicleAuthorizationPeriodRulesTests`，11 用例）。
- [ ] 货源状态测试。
- [ ] 货源版本测试。
- [ ] 报价状态转换测试。
- [ ] 议价轮次测试。
- [ ] 成交状态测试。
- [ ] 权限规则测试。
- [x] 车辆管理服务测试（`VehicleManagementServiceTests`，19 用例，覆盖创建/修改/分页/禁用/注销/未结束授权拦截）。

### 14.2 集成测试

> 2026-12-30：集成测试 56/56 通过（含认证链路 1、DB05 结构 3、车辆证件服务 52）。

- [x] 注册登录集成测试（`AuthServiceIntegrationTests`：注册、重复注册拦截、登录、轮换、重放拒绝、退出后拒绝刷新、禁用账户拒绝登录）。
- [ ] 司机审核集成测试。
- [ ] 车辆审核集成测试（审核服务未实现，未覆盖）。
- [ ] 车辆授权集成测试（当前仅有 DB05 结构断言，授权业务场景未覆盖）。
- [x] 车辆证件服务集成测试（`VehicleCertificateServiceTests`，52 用例：创建/修改/新版本/版本列表/权限隔离）。
- [ ] 货源发布集成测试。
- [ ] 货源审核集成测试。
- [ ] 司机浏览货源集成测试。
- [ ] 报价提交集成测试。
- [ ] 议价集成测试。
- [ ] 报价接受集成测试。
- [ ] 成交创建集成测试。
- [ ] 文件权限集成测试。

### 14.3 并发测试

> 2026-12-29：并发保护已在授权服务实现（Serializable + `sp_getapplock`），并发场景测试全部未执行。

- [ ] 同一司机并发提交报价。
- [ ] 同一货源并发接受不同报价。
- [ ] 同一报价并发议价。
- [ ] 同一报价并发接受和撤回。
- [ ] 货源修改与报价提交并发。
- [ ] 货源修改与报价接受并发。
- [ ] 同一司机车辆授权并发创建。
- [ ] 报价历史序号并发生成。
- [ ] 重复成交请求测试。

### 14.4 安全测试

> 2026-12-29：重放防护已有集成测试覆盖；JWT 认证中间件未接入，其余安全测试未开始。

- [ ] JWT 认证测试。
- [x] Refresh Token 重放测试（含于认证集成测试）。
- [ ] 用户资源越权测试。
- [ ] 货主报价越权测试。
- [ ] 司机报价越权测试。
- [ ] 后台权限测试。
- [ ] 敏感信息脱敏测试。
- [ ] 文件越权访问测试。
- [ ] SQL 注入防护测试。

### 14.5 业务闭环验收

> 2026-12-29：未开始。

- [ ] 个人货主成功注册。
- [ ] 个人司机成功注册。
- [ ] 司机资料审核通过。
- [ ] 车辆资料审核通过。
- [ ] 车辆授权有效。
- [ ] 货主发布货源。
- [ ] 货源审核通过。
- [ ] 司机浏览货源。
- [ ] 司机提交报价。
- [ ] 双方完成议价。
- [ ] 货主接受最终报价。
- [ ] 系统生成唯一成交记录。
- [ ] 货源状态更新为成交。
- [ ] 其他未完成报价失效。
- [ ] 全部历史记录完整。

---

## 阶段十五：部署与交付

> 2026-12-29：未开始。

- [ ] 整理后端配置。
- [ ] 整理前端生产构建配置。
- [ ] 整理 SQL Server 部署说明。
- [ ] 整理文件存储部署说明。
- [ ] 配置 HTTPS。
- [ ] 配置生产环境密钥。
- [ ] 配置数据库备份。
- [ ] 配置日志保留策略。
- [ ] 完成部署测试。
- [ ] 完成业务验收。
- [ ] 编写部署文档。
- [ ] 编写运维文档。
- [ ] 编写用户操作说明。
- [ ] 输出最终版本交付清单。

---

## 最终验收条件

- [ ] 一期 25 张表结构符合 R3.1 基线，或存在已批准的版本变更。
- [ ] EF Core 映射与实际数据库一致。
- [ ] Migration 经 SQL Server 实际执行验证。
- [ ] 用户认证和权限控制有效。
- [ ] 司机和车辆资格校验有效。
- [ ] 货源发布和审核正常。
- [ ] 报价与议价正常。
- [ ] 报价接受与成交创建原子性正确。
- [ ] 业务历史完整。
- [ ] 敏感信息得到保护。
- [ ] 核心并发测试通过。
- [ ] 核心业务闭环验收通过。
- [ ] 不包含一期范围外的运输履约功能。

## 开发进度记录

每完成一个阶段，更新本文件的任务状态，并记录：

- 完成时间。
- 修改文件。
- 测试结果。
- 验证证据。
- 遗留问题。

不得只修改任务勾选状态而不提供实际完成证据。

### 2026-12-29 记录

1. **阶段一 1.2/1.3 完成**：R3.1 建库脚本在隔离库 `CityRelay_R31_Verify` 实际执行成功，`02_建库后结构核验.sql` 全部通过；修复脚本缺陷 DDL-001（补 `SET QUOTED_IDENTIFIER ON`/`SET ANSI_NULLS ON`）。证据：`docs/database/06-R3.1建库核验与差异报告.md`。
2. **阶段二大部分完成**：25 实体 + 25 配置 + `CityRelayDbContext`（25 DbSet）+ 初始 Migration `20261229095731_InitialCreate`（25 张表）。遗留：EF 模型与基线 262 处差异（CON-001/002/003 待确认）；DB06/07/08/13 共 11 张表未做基线比对；9 个枚举未建；UTC/UpdatedAt 统一机制未建。
3. **阶段四服务层完成**：`AuthService`（注册/登录/刷新/轮换/重放防护/退出）+ `SecurityCryptoService`（HMAC/AES-GCM/JWT 签发）+ `AuthController`。遗留：JWT Bearer 认证中间件未接入、资料管理/身份绑定解绑/注销规则未实现。
4. **测试证据**：`dotnet build` 0 警告 0 错误；`CityRelay.UnitTests` 11/11 通过；`CityRelay.IntegrationTests` 4/4 通过（本地 SQL Server 测试库，含认证链路集成测试）。

### 2026-12-30 记录

1. **EF 与基线大幅对齐**：`Vehicle` 改用 `VehicleStatus`（CON-001 解决）、`DriverVehicle` 移除 EF 侧多余列（CON-002 解决）、`Users` 采用 `UserStatus`（CON-003 解决）、证件体系字段对齐基线（`CertificateNo`/`CertificateNumberCiphertext+Hash`/`IssueDate`/`ExpiryDate` 等）、DB05 约束与索引改用基线命名（重复 `CK_DriverVehicles_RevocationFields` 消除）。自动化重测：差异 262 → **44**（列级 0、CHECK 0，剩外键命名 20 + EF 自动外键索引 24）。证据：06 报告 2026-12-30 附录。
2. **阶段七车辆管理服务层完成**：`VehicleManagementService`（创建/修改/分页查询/禁用/注销，RowVersion 并发控制 + 未结束授权拦截）、`VehicleCertificateService`（证件创建/修改/新版本/版本列表，IsCurrent 管理）；`IVehicleAuditService` 仅有接口无实现。新增枚举 3 个（VehicleStatus、VehicleCertificateType、VehicleCertificateStatus），累计 16 个。
3. **测试证据**：`dotnet build` 0 错误（完整重建有 18 个 CS8602 可空警告，全部位于 `VehicleCertificateServiceTests.cs`，待修复）；`CityRelay.UnitTests` 30/30（含 SQL Server 测试库时）；`CityRelay.IntegrationTests` 56/56。
4. **遗留**：44 处模型差异、Migration 执行验证、JWT Bearer 中间件、7 个枚举、车辆审核服务实现、车辆控制器（Web API 层）、`WeatherForecastController` 模板残留清理、测试文件空引用警告修复。

### 2026-12-30 记录（第二次：结构差异归零与 Migration 验证）

1. **结构差异归零**：为 10 个外键补显式 `HasConstraintName`（`FK_UserIdentities_Users`、`FK_UserSessions_Users`、`FK_UserSessions_Replaced`、`FK_RolePermissions_Roles`、`FK_RolePermissions_Permissions`、`FK_UserRoles_Users`、`FK_UserRoles_Roles`、`FK_Drivers_Users`、`FK_DriverCertificates_Driver`、`FK_DriverAuditRecords_Driver`）；在 `CityRelayDbContext.ConfigureConventions` 中移除 `ForeignKeyIndexConvention`，抑制 24 个 EF 自动外键索引（经基线负责人确认移除，不修订基线）。
2. **自动化比对**：新增 `docs/database/sql/03_EF模型与基线结构比对.sql`。`CityRelay_EfModel`（`EnsureCreated`）与 `CityRelay_Migration_Verify`（Migration 脚本执行）分别与 `CityRelay_R31_Verify` 比对，表/列/外键/索引/CHECK 差异均为 0；对象计数 25/354/56/95/72/66 三方一致。
3. **Migration 验证**：删除未执行的旧迁移并重新生成 `20261230091620_InitialCreate`，脚本在 SQL Server 2025 实际执行成功；`02_建库后结构核验.sql` 全部通过。
4. **已知差异**：66 个默认值约束命名（基线 `DF_Table_Column` vs EF 自动 `DF__Table__Column__hash`），取值语义等价，经确认接受并记录在 06 报告第 11.5 节。
5. **测试与校验**：`dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告（修复 `VehicleCertificateServiceTests.cs` 18 个 CS8602，改用既有 `GetDatabase()` 辅助方法）；单元测试 30/30；集成测试 56/56；`openspec validate --all --strict` 10/10。
6. **遗留**：JWT Bearer 认证中间件、`IVehicleAuditService` 实现与车辆控制器、7 个缺失枚举、`WeatherForecastController` 模板残留、UTC/UpdatedAt 统一机制、Migration 专用集成测试。
