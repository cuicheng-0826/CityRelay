# 城际物流平台 V1.0 — AI 项目接手提示词

你现在正式接手《城际物流平台 V1.0》项目。

这是一个已完成一期业务范围收敛、R3.1 数据库基线设计与实际执行核验、EF Core 与基线结构差异归零的项目。数据库层、认证管道、车辆管理、司机管理、货源管理五个模块的业务服务与 Web API 已落地并通过全部自动化验证；剩余待做的是报价与议价、撮合成交记录、文件与审计，以及后台 RBAC 权限判定。

你的任务是在不改变既定业务范围和数据库设计原则的前提下，继续完成一期剩余业务模块的开发与验证。

## 一、首先阅读项目文件

以仓库根目录为基准，必须先阅读：

1. `README.md` — 项目总览、代码现状、本机验证记录与待办清单（**信息密度最高，先读**）。
2. `docs/AGENTS.md` — 开发纪律与 OpenSpec 工作流。
3. `docs/project.md` — 项目定位与约束。
4. `docs/AI_HANDOFF_PROMPT.md` — 本文件。
5. `docs/database/README.md` — 数据库文档包导航。
6. `docs/database/06-R3.1建库核验与差异报告.md` — **第 11 节为最新结论**（差异已归零），接手必读。
7. `docs/openspec/specs/` 下 8 个基线规范（account-and-access、role-and-permission、driver-and-vehicle、freight-publishing、quotation-and-negotiation、deal-record、file-config-audit、database-baseline）。
8. `docs/openspec/changes/` 下 **6 个活跃变更**（均未归档；`archive/` 下有 1 个已归档变更 `2026-12-31-audit-actor-type-wording`，其 delta 已并入基线 `specs/file-config-audit/spec.md`）：
   - `r3-1-initial-implementation` — R3.1 基线导入。
   - `db05-vehicle-authorization-service` — 司机车辆授权服务与测试体系。
   - `auth-profile-and-vehicle-audit` — JWT 认证管道、用户资料与身份管理、车辆资料审核、枚举统一。
   - `driver-profile-and-certificate` — 司机档案、审核、证件、资格判定（**四项业务语义已确认**）。
   - `freight-publishing-and-audit` — 货源档案、审核、指定司机名单、附件、浏览可见性、版本递增与旧报价失效（**6 项业务待确认**）。
   - `quotation-and-negotiation` — 报价与议价（DB07，**已完成**，14 条新增需求；第 6 节 5 项业务待确认）。
9. `docs/openspec/docs/` 下全部配套文档，尤其 `08-已知限制与待验证事项.md`（逐项记录已完成/待完成边界）。
10. `docs/openspec/docs/09-AI开发交接指南.md` — 文档优先级与冲突处理规则。
11. `docs/database/sql/01_城际物流平台_V1.0_完整建库脚本_R3.1.sql`、`02_建库后结构核验.sql`、`03_EF模型与基线结构比对.sql` — 必须实际读取建库脚本全文。
12. `docs/database/tables/DB07_报价管理/`（`19_Quotations.md`、`20_QuotationRecords.md`）与 `DB08_撮合成交记录/` — 下一阶段直接依据。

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

**基线状态（2026-12-30 第五次复测）：**

- R3.1 建库脚本已在 SQL Server 2025 实际执行成功：25 张表、主键 25、外键 56（全部 NO ACTION）、CHECK 72、UQ 30、过滤唯一索引 5、复合外键 3、ROWVERSION 11 张表。核验脚本 `02_建库后结构核验.sql` 全部通过。
- 已修复脚本缺陷 DDL-001：开头补充 `SET QUOTED_IDENTIFIER ON;` 与 `SET ANSI_NULLS ON;`（否则过滤唯一索引在 sqlcmd/ODBC 默认设置下执行失败）。
- **EF Core 模型与 R3.1 基线的结构差异已从最初的 262 处收敛至 0 处**（表/列/外键/索引/CHECK 全部一致），对象计数三方一致：25 表 / 354 列 / 56 外键 / 95 索引 / 72 CHECK / 66 默认约束。
- 初始 Migration `20261230091620_InitialCreate` 已在 SQL Server 实际执行验证（`CityRelay_Migration_Verify`），与基线逐项比对差异归零。
- **唯一保留的已知差异**：66 个默认值约束的命名（基线 `DF_Table_Column` vs EF 自动 `DF__Table__Column__hash`），取值语义等价，**已确认接受**，不再作为待办。
- 本地保留验证库 `CityRelay_R31_Verify`，可复查，可随时删除。
- 任何对 R3.1 脚本的修订都必须按 AGENTS.md 要求提供修改原因、业务影响、兼容性、迁移与回滚方案。

## 五、技术栈

后端：C# / .NET 10 / ASP.NET Core Web API / EF Core 10.0.16（Microsoft.EntityFrameworkCore.SqlServer）。

前端：Vue 3 / TypeScript / Element Plus / Pinia / Vue Router（前端工程暂未纳入本仓库）。

架构：前后端分离、模块化单体、Clean Architecture 风格。src 下分 `CityRelay.Domain` / `CityRelay.Application` / `CityRelay.Infrastructure` / `CityRelay.WebApi` / `CityRelay.UnitTests` / `CityRelay.IntegrationTests`。

依赖方向：`WebApi → Infrastructure → Application → Domain`（`Infrastructure` 同时直接引用 `Domain`）。单一主 `CityRelayDbContext`。

## 六、OpenSpec 纪律（已通过校验）

- OpenSpec 根目录为 `docs/openspec/`（含 `config.yaml`），CLI 2.2.0。校验命令在该目录执行：`openspec validate --all --strict`，当前 **13/13 通过（8 个基线 spec + 5 个变更），0 失败 0 警告**。
- 基线 spec 格式：`## Purpose` + `## Requirements`，需求为 `### Requirement: REQ-XX-NNN 名称`，每条需求至少一个 `#### Scenario:`（WHEN/THEN/AND）。修改时保持此格式与 REQ 编号。
- 行为或架构变更必须走变更流程：在 `changes/<change-name>/` 建 `proposal.md`、`tasks.md`、`specs/<capability>/spec.md` delta（必要时补 `design.md`）；完成后再归档并入基线，**不得直接改写基线规范**。
- 变更的 `tasks.md` 勾选状态必须与真实代码和测试证据一致。

## 七、当前真实进度（截至 2026-12-31 复核）

**已完成并已实测验证：**

1. **数据库层完全对齐**：25/25 张表实体与 EF Core Fluent API 配置落地；结构差异归零；初始 Migration 已实际执行并逐项比对通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
2. **枚举体系**：`src/CityRelay.Domain/Enums/` 下共 **29 个**业务枚举，其中 **26 个**已改为 `: byte` 底层（库结构仍为 `TINYINT`/`BIT` 不变）。2026-12-30 随 `auth-profile-and-vehicle-audit` 补建 12 个；2026-12-31 随 DB07 将 `QuotationStatus`、`QuotationActionType` 一并枚举化。**仍有 3 个为 `int` 底层、靠 `.HasConversion<byte>()` 落库**：`VehicleAuditStatus`、`VehicleType`、`FreightDealStatus`。其中 `FreightDealStatus` 属 DB08，**在实现撮合成交时建议一并做 `: byte` 枚举化**（与既有模块的既有做法一致：改底层类型后移除 `HasConversion<byte>()`，EF 模型快照零变化）。
3. **认证与安全**：`AuthService`（注册/登录/Refresh Token 轮换/重放防护/退出）+ `SecurityCryptoService`（HMAC-SHA256 检索摘要、AES-256-GCM 加密、SHA-256 Token 哈希、HS256 JWT 签发）+ `AuthController`。**JWT Bearer 中间件已接入 `Program.cs`**（校验参数与签发参数同源于 `JwtTokenValidationFactory`，限定 HS256）；默认授权策略要求已认证用户，注册/登录/刷新/健康检查显式匿名；`AccountStatusMiddleware` 使禁用或注销账户的既有令牌立即失效。
4. **用户资料与登录身份**：`IUserProfileService` / `UserProfileService` 实现资料查询与修改、登录身份绑定与解绑（至少保留一个身份）、账户注销（撤销全部会话但保留身份绑定，避免同一身份重复注册账户）。
5. **车辆管理**：`VehicleManagementService`（创建/修改/分页查询/禁用/注销，RowVersion 并发控制 + 未结束授权拦截）、`VehicleCertificateService`（证件版本管理、`IsCurrent`、审核状态流转）、`VehicleAuditService`（提交/通过/拒绝/待审核分页/审核历史，车辆状态更新与审核历史新增同事务提交）。车辆控制器已落地，`WeatherForecastController` 模板残留已清理。
6. **司机车辆授权**：`DriverVehicleAuthorizationService`（Serializable 事务 + `sp_getapplock` 锁资源 `DriverVehicle:{driverId}:{vehicleId}`、半开区间 `[StartAt, EndAt)`）。
7. **司机管理（DB04）**：司机档案管理（建立/查询/修改/状态变更，同一用户唯一档案、唯一 `DriverNo`、修改强制重置审核状态并清除审核痕迹）、司机资料审核（提交/通过/拒绝/待审核分页/审核历史，重新提交使用独立 `Resubmitted` 动作）、司机证件管理（新增/修改/换发新版本/提交审核/通过/拒绝/版本列表，证件号 AES-256-GCM 密文 + HMAC 摘要查重，换发保留旧版本不改写其审核结果）、司机资格判定（账户状态、档案存在性、司机状态、审核状态、必要证件逐项依据）。
8. **货源管理（DB06）**：货源档案管理（发布/查询/修改/状态变更，唯一 `FreightNo`、初始版本 1、状态草稿、敏感字段密文存储、修改采用全量替换语义且敏感字段未携带时保留原值、修改后强制重置审核状态）、货源资料审核（提交/通过/拒绝/重新提交/待审核分页/审核历史，拒绝强制校验意见非空，审核记录留存动作发生时的货源版本）、指定司机名单（公开可见货源拒绝维护名单、司机不存在或已注销拒绝添加、不可重复添加、指定司机模式名单为空拒绝提交审核）、货源附件（校验文件存在/分类/状态/归属、同一货源不可重复关联、移除只解关联不删文件本体）、货源浏览与可见性（三种可见范围、指定司机名单内优先排序、司机仅可见起点地址与装货联系电话）、货源版本与旧报价失效（修改影响报价条件字段时递增 `FreightVersion`，同事务失效旧版本未完成报价并写入报价历史）。
9. **报价与议价（DB07）**：司机提交报价（复用 `IDriverQualificationService` 判定司机资格、校验车辆状态与审核、他人车辆须有有效授权、货源须招募中且审核通过且未过期、指定司机模式须在名单内、金额按定价模式校验、币种须与货源一致、快照固化、重复有效报价由过滤唯一索引拦截并转为可读错误）、修改报价金额（状态保持待确认）、货主发起议价（状态推进到议价中，**不改写报价金额**，议价金额只存于历史）、司机还价（状态保持议价中）、司机接受货主议价金额（金额改写为议价金额，状态回到待确认，议价轮次不递增）、货主接受（版本一致性 + 跨表资格复检，状态推进到**已接受（3）**）、货主拒绝、司机撤回、报价详情与列表查询、报价历史查询。`QuotationStatus` 与 `QuotationActionType` 已 `: byte` 枚举化。
10. **测试基线**：单元测试 **93/93 通过 0 失败 0 跳过**；集成测试 **210/210 通过 0 失败 0 跳过**（含认证链路、车辆、用户资料、JWT 管道、司机模块、货源模块、报价模块）。

**已确认的业务语义（不得再反复询问）：**

- 司机一期必备证件 = 身份证 + 驾驶证；从业资格证非必备（`DriverQualificationRules.RequiredCertificateTypes`）。
- 司机资料修改后强制重置审核状态为未提交（与车辆侧一致）。
- 司机状态变更权限归属：用户侧自助入口**只允许本人注销**；禁用与恢复正常属平台侧动作，RBAC 落地前自助接口直接拒绝。
- 司机证件正反面附件为**选填**。
- 货源修改采用**全量替换语义**：请求携带的非敏感字段整体覆盖原值；未携带的可空字段按清空处理并计为字段变化；起点地址、终点地址、装货电话、卸货电话等敏感字段未携带时保留原值。客户端需先读详情再整体提交。
- 报价与成交历史的操作人类型以代码定义为准：**1 司机、2 货主、3 系统、4 平台后台管理员**（2026-12-31 裁定；原基线表设计文档写作「1 货主、2 司机、3 管理员、4 系统」，已修订）。**不要与审核记录表使用的 `AuditOperatorType` 混用**——后者取值为 1 普通用户、2 平台后台管理员、3 系统。

**待项目负责人确认（不得自行拍板）：**

- 货源变更提案 `freight-publishing-and-audit/proposal.md` 第 6 节共 6 项（可见性与司机资格关系、`CargoType`/各单位字段字典、分页上限与默认排序、附件数量与大小上限、是否允许重新上架、全量替换语义是否符合客户端预期）。
- 报价变更提案 `quotation-and-negotiation/proposal.md` 第 6 节剩余 5 项（货主议价是否立即改写金额、司机改价的定价模式限制、拒绝后能否重新报价、议价中能否直接接受、接受推进到已接受还是已成交）。其中 `OperatorType` 语义已于 2026-12-31 裁定，见上方「已确认的业务语义」。
- `FileRecords.FileCategory` 6—9、`FileRecords.FileStatus = 3` 的业务语义。

**尚未实现：** 后台 RBAC 角色/权限判定（审核接口当前只校验审核人账户有效性）、撮合成交记录（DB08）、文件管理与审计写入（DB13）、前端工程。

> 说明：`PlatformRoleCodes`（`PLATFORM_ADMIN` / `PLATFORM_AUDITOR`）与 `DomainValidationLimits`（最小议价轮次、车辆类型编码上下限）两个常量类**已存在于** `src/CityRelay.Domain/Constants/`，但目前**仍无任何业务代码引用**；RBAC 与成交模块落地时应接入，不要重复创建，也不要在未接入前当作已生效能力。

## 八、接手后的工作顺序

**第一项工作：报价与议价（DB07）—— 已完成（2026-12-31）。** 详见 `changes/quotation-and-negotiation/`。下一步转入撮合成交记录。

**第二项工作：撮合成交记录（DB08）。** `FreightDeals` / `FreightDealRecords`，承接 DB07 的接受事务。关键约束：
- `FreightDeals` 复合外键 `(QuotationId, FreightId, DriverId, VehicleId, FreightVersion)` → `Quotations` 候选键；以及 `(FreightId, PublisherUserId, FreightVersion)` → `Freights` 候选键。
- `UNIQUE(FreightId)` 与 `UNIQUE(QuotationId)` 保证一货源最多一条成交、一报价最多成交一次。
- 接受报价与创建成交必须在**同一事务**（基线 spec REQ-DEAL-013）：锁定货源与报价、校验货主身份、货源状态、报价状态、货源版本、司机车辆资格、授权、金额币种、更新报价为已接受、写报价历史、建 `FreightDeals`、报价改为已成交、失效其他未完成报价、货源改为已成交、写成交历史。
- **DB07 当前只把报价推进到「已接受（3）」**，推进到「已成交（7）」与 `FreightDeals` 创建属于 DB08 的同一事务，接缝在 `QuotationManagementService.AcceptAsync`。
- 成交快照必须完整（货源标题、货物、重量体积数量、起终点地址密文、装货时间、车型要求、车辆车牌与车型）。
- `FreightDealStatus` 仍是 `int` 底层，DB08 实现时建议一并 `: byte` 枚举化。
- `FreightDealRecord.ActionType` 目前仍是裸 `byte`（基线文档语义为 1 成交创建、2 申请解除、3 确认解除、4 拒绝解除、5 管理员取消），DB08 需新建 `FreightDealActionType` 枚举；`FreightDealRecord.OperatorType` 已是强类型 `OperatorType` 枚举，无需改动。
- 解除申请、解除审核、解除拒绝、取消四个操作均属 DB08；解除或取消后 MUST NOT 自动重新开放货源。
- 成交历史的 `OperatorType` 按已裁定口径写入：**1 司机、2 货主、3 系统、4 平台后台管理员**。各 `ActionType`（1 成交创建、2 申请解除、3 确认解除、4 拒绝解除、5 管理员取消）分别对应哪个主体，属 DB08 实现时的业务语义映射，**须在 DB08 提案中逐条确认后再写码**。

**第三项工作：文件管理与审计（DB13）。** `FileRecords` / `SystemConfigurations` / `AuditLogs`，并把已存在但未被引用的 `PlatformRoleCodes`、`DomainValidationLimits` 接入相应业务代码。

**第四项工作：后台 RBAC 角色权限判定。** 补齐所有审核接口（车辆审核、司机审核、货源审核）的角色状态、权限码与资源归属校验；届时开放司机禁用与恢复正常的平台侧入口。

**第五项工作：** 并发与安全测试补强、前后端联调、前端工程。

## 九、必须重点保证的业务规则

- 用户可以同时是货主和司机；货主和司机不是后台 RBAC 角色。
- 司机报价必须检查司机和车辆资格。
- 司机使用他人车辆必须有有效授权；授权时间段半开区间 `[StartAt, EndAt)`，不得重叠。
- 货源版本变化必须处理旧报价（已在货源侧实现失效逻辑，DB07 需与之对齐）。
- 报价状态与 `IsActive` 必须一致；报价历史必须完整；历史序号必须并发安全。
- 报价接受与成交创建必须处于同一事务；同一货源不能重复成交。
- 成交快照不得被后续资料修改覆盖。
- 业务历史不得随意物理删除。

## 十、开发过程中的处理原则

1. 已经明确的方案不要反复询问；普通技术细节优先采用项目既定推荐方案。
2. 不得为了代码方便改变数据库设计；不得擅自扩大一期范围。
3. 发现设计问题时先报告；重大业务取舍必须等待确认（尤其是第七节列出的待确认项）。
4. 修改行为时同步补充自动化测试；**未实际运行并检查结果，不得声称构建、测试、Migration 或 OpenSpec 校验成功**。
5. 每个阶段输出可核对的文件与测试结果，不得伪造任何验证结论。

### 10.1 已踩过的工程坑（接手前务必阅读）

以下五点是本项目已实证的坑，重构或新建类似逻辑时直接沿用结论，不要重新踩：

1. **`FreightVersion` 无法通过 EF 变更跟踪修改。** 它属于唯一键 `UQ_Freights_DealMatch` 且被成交复合外键 `FK_FreightDeals_FreightPublisherVersion` 引用，EF Core 会抛 `The property 'Freight.FreightVersion' is part of a key and so cannot be modified`。解法：用带并发谓词的 `ExecuteUpdateAsync` 递增版本，陈旧版本影响 0 行时抛 `DbUpdateConcurrencyException`。同理，`EntityEntry.ReloadAsync` 也会触发键保护（回填唯一键属性），必须改为 `Entry(freight).State = EntityState.Detached` 后手工赋值。
2. **`ExecuteUpdate` 的并发谓词必须用 `SaveChanges` 之后刷新过的 `RowVersion`**，用客户端传入的旧令牌永远匹配不到行。
3. **枚举请求未显式赋值时取值为 0**，落在基线 `CHECK` 约束（仅接受 1—N）之外，会在 `SaveChanges` 时抛 CHECK 冲突。服务层必须在写库前用 `Enum.IsDefined` 校验并给出可读错误信息。
4. **DI 注册必须依赖接口而非具体类。** `FreightBrowseService` 曾直接依赖 `FreightManagementService` 具体类，而容器只注册接口，`ValidateOnBuild` 失败导致 WebApi JWT 管道用例全部失败。共享映射逻辑抽到独立映射器（如 `FreightDtoMapper`），服务之间不直接依赖。
5. **`OperatorType` 的 1—4 语义已于 2026-12-31 裁定，按代码侧执行。** 取值为 **1 司机、2 货主、3 系统、4 平台后台管理员**（`Domain/Enums/OperatorType.cs`）。原基线表设计文档（`DB07/20_QuotationRecords.md`、`DB08/22_FreightDealRecords.md`）写作「1 货主、2 司机、3 管理员、4 系统」，1 与 2 的主体正好互换，两份文档已修订；两端均只受 `CHECK (OperatorType IN (1,2,3,4))` 约束，因此结构比对查不出此类语义差异，**同类问题只能靠人工核对文档与枚举定义**。已写入的 `OperatorType.System`（=3）历史记录按裁定后语义正确，无需修数据。**不要与审核记录表使用的 `AuditOperatorType` 混用**——后者取值为 1 普通用户、2 平台后台管理员、3 系统，与本枚举不是同一个语义空间。

## 十一、验证环境备注

- .NET SDK 10.0.400；OpenSpec CLI 2.2.0（校验命令在 `docs/openspec` 目录执行）。
- 本地 SQL Server 2025（localhost,1433）；连接凭据不写入任何文档或仓库文件，通过环境变量或本机配置提供。
- **集成测试必须显式传 `--settings src/CityRelay.IntegrationTests/.runsettings`**，该文件注入 `CITYRELAY_TEST_SQLSERVER` 与 `CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1`；文件含本地 SQL 账号凭据且已被 `.gitignore` 忽略，**不可提交、不可直接回显**。不传 `--settings` 时单元测试中的 19 项车辆用例会按 Inconclusive 跳过。
- **Windows 集成身份限制**：本机 Windows 集成身份为 `Guest`，`Trusted_Connection=True` 与 `sqlcmd -E` 均无法登录；sqlcmd 需使用连接串中的 SQL 账号，且 SQL 脚本路径含中文时须先复制为 ASCII 路径并用 `cygpath -w` 转换。脚本内使用 `:setvar` 变量时须写成 `$(BaseDb)` 形式（`:` 前缀是 sqlcmd 命令前缀，会被 shell 误解析）。
- 验证库：`CityRelay_R31_Verify`（R3.1 基线，保留）、`CityRelay_EfModel`（模型比对用）、`CityRelay_Migration_Verify`（迁移验证用）；后两者可随时按需重建。
- 基线比对流程：重建 `CityRelay_EfModel` 与 `CityRelay_Migration_Verify` → 两者各跑 `02_建库后结构核验.sql` → 跑 `03_EF模型与基线结构比对.sql` 归零差异。

## 十二、当前实测基线（2026-12-31 复验）

| 项目 | 结果 |
| --- | --- |
| `dotnet build CityRelay.sln --no-incremental` | 0 错误 0 警告 |
| `CityRelay.UnitTests` | 93 / 93 通过，0 失败 0 跳过 |
| `CityRelay.IntegrationTests` | 210 / 210 通过，0 失败 0 跳过 |
| `openspec validate --all --strict`（在 `docs/openspec` 下执行） | 14 / 14 通过，0 失败 0 警告 |
| `dotnet ef migrations has-pending-model-changes` | 无待变更 |
| EF Core 模型 vs R3.1 基线比对 | 0 处差异；对象计数三方一致 25/354/56/95/72/66 |

最终目标：

在完整遵守《城际物流平台 V1.0》既定业务范围、OpenSpec 与 R3.1 数据库基线的前提下，继续完成报价与议价、撮合成交记录、文件与审计及后台 RBAC，完成一期信息撮合平台的开发与验证。
