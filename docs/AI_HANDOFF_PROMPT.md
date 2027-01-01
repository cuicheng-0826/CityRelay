# 城际物流平台 V1.0 — AI 项目接手提示词

你现在正式接手《城际物流平台 V1.0》项目。

这是一个已完成一期业务范围收敛、R3.1 数据库基线设计与实际执行核验、EF Core 与基线结构差异归零的项目。数据库层、认证管道、车辆管理、司机管理、货源管理、报价与议价、撮合成交记录、文件与审计（DB13）、后台角色权限（DB03 RBAC）九个后端模块的业务服务与 Web API，前端工程（`src/cityrelay-web`，核心业务主流程 + 后台独立登录与独立布局的后台管理页面 + 按权限码展示入口），以及前后端本地 Docker 容器化部署（前端 Nginx 反向代理 + 后端 API，`Dockerfile` + `docker-compose.yml`）已落地并通过验证；后台用户列表、司机列表（状态筛选与变更）与订单列表页面已补齐，后台管理员写操作（用户禁用/恢复、订单取消/解除处置）、后台司机证件审核模块、司机档案/证件/车辆资料/车辆证件四类审核开关、后台货源列表（含查看详情与上架/恢复上架/下架操作列，仅平台管理员可执行写操作）与文件管理独立页面已落地；剩余待做的是前端测试与工具链与 OpenSpec 变更归档（成交解除审核已由订单管理页承载，是否另设独立页面待确认）。

你的任务是在不改变既定业务范围和数据库设计原则的前提下，继续完成一期剩余工作的开发与验证。

## 一、首先阅读项目文件

以仓库根目录为基准，必须先阅读：

1. `README.md` — 项目总览、代码现状、本机验证记录与待办清单（**信息密度最高，先读**）。
2. `docs/AGENTS.md` — 开发纪律与 OpenSpec 工作流。
3. `docs/project.md` — 项目定位与约束。
4. `docs/AI_HANDOFF_PROMPT.md` — 本文件。
5. `docs/database/README.md` — 数据库文档包导航。
6. `docs/database/06-R3.1建库核验与差异报告.md` — **第 11 节（差异归零）、第 13 节（2026-12-31 经批准的唯一约束调整：`Drivers.UserId` 改为过滤唯一索引）与第 14 节（2026-12-31 经批准：`Users` 新增 `PasswordHash` 列）为最新结论**，接手必读。
7. `docs/openspec/specs/` 下 9 个基线规范（account-and-access、role-and-permission、driver-and-vehicle、freight-publishing、quotation-and-negotiation、deal-record、file-config-audit、database-baseline、frontend-admin）。
8. `docs/openspec/changes/` 下 **26 个活跃变更**（均未归档；`archive/` 下有 2 个已归档变更：`2026-12-31-audit-actor-type-wording`（delta 已并入基线 `specs/file-config-audit/spec.md`）与 `2027-01-01-admin-write-operations`（delta 已并入基线 `specs/account-and-access/spec.md` 并新建 `specs/frontend-admin/spec.md`））：
   - `r3-1-initial-implementation` — R3.1 基线导入。
   - `db05-vehicle-authorization-service` — 司机车辆授权服务与测试体系。
   - `auth-profile-and-vehicle-audit` — JWT 认证管道、用户资料与身份管理、车辆资料审核、枚举统一。
   - `driver-profile-and-certificate` — 司机档案、审核、证件、资格判定（**四项业务语义已确认**）。
   - `freight-publishing-and-audit` — 货源档案、审核、指定司机名单、附件、浏览可见性、版本递增与旧报价失效（**6 项业务待确认**）。
   - `quotation-and-negotiation` — 报价与议价（DB07，**已完成**，14 条新增需求；第 6 节 5 项业务待确认）。
   - `deal-record-lifecycle` — 撮合成交记录（DB08，**已完成**，12 条新增需求；接受事务补完、解除申请/审核/取消、成交历史）。
   - `file-config-audit-service` — 文件管理、审计日志与系统配置（DB13，**已完成**，9 条新增需求；文件分类与状态语义已确认，第 8 节 5 项遗留）。
   - `rbac-permission-enforcement` — 后台 RBAC 权限判定、角色与权限管理接口、审核与处置接口权限码判定、司机平台侧状态入口（DB03，**已完成**，7 条新增需求）。
   - `frontend-web-application` — 前端工程（`src/cityrelay-web`，Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite）、HTTP 封装与令牌刷新、认证与路由守卫、核心业务主流程页面、后台占位页、司机审核 `submit`/`history` 端点补齐（**已完成（首期）**，8 条新增需求；第 8 节 5 项遗留）。
   - `local-docker-deployment` — 本地 Docker 部署（前端 Nginx 反向代理 + 后端 API）：后端运行镜像 `Dockerfile`（ASP.NET Core 10 运行时、非 root、8080）、前端运行镜像 `src/cityrelay-web/Dockerfile`（`nginx:1.27-alpine`，复制宿主机 `npm run build` 产物 `dist/`）与 `nginx/default.conf`（静态托管、SPA 路由回落、`/api/` 与 `/health` 反向代理到 `cityrelay-api:8080`、上传上限、gzip 与缓存）、`docker-compose.yml`（`cityrelay-web` 8080:80 + `cityrelay-api` 5237:8080、`.env` 注入、文件卷、健康检查）、`.env.example`、`Database:ApplyMigrationsOnStartup` 启动迁移开关（**已完成**，8 条新增需求）。
   - `admin-management-frontend` — 后台管理前端页面与当前用户权限码查询：审核管理（车辆/司机/货源待审核列表与通过/拒绝、司机平台侧禁用与恢复正常）、角色权限（角色、权限、用户角色）、系统配置、审计日志页面；后端新增 `GET /api/rbac/me/permissions` 与 2 项集成测试；前端按权限码控制后台菜单与页面入口（**已完成**，6 条新增需求）。
   - `admin-portal-separation` — 后台管理独立登录与页面隔离：后端新增 `POST /api/auth/admin/login`（账户正常且至少持有一个经启用角色获得的启用权限，否则 403 且不创建会话）与 5 项集成测试；前端独立登录页 `/admin/login` 与 `AdminLayout`、`/admin/**` 独立路由守卫，普通端 `AppLayout` 与 `/login` 彻底移除后台菜单与 `/admin/**` 路由；入口同域 `http://localhost:8080/admin/`（**已完成**，3 条新增需求：REQ-AUTH-009、REQ-ADMIN-FE-007～008）。
   - `driver-reregistration` — 司机注销后重新建立档案：`Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 调整为过滤唯一索引 `UX_Drivers_UserId_Active WHERE DriverStatus<>3`（迁移 `20261231113100_DriverReregistration`，**经项目负责人批准**）；注销后可新建独立档案（新 `DriverNo`、正常/未提交），旧注销档案保留为历史；当前档案/资格取最新档案、指定司机货源仅按当前未注销档案判定、本人报价/成交按全部档案查询、已注销档案不参与审核；前端司机档案页注销态提供「重新建立司机档案」入口，司机证件页注销态提示并禁用维护（**已完成**，MODIFIED `REQ-DV-001` + ADDED `REQ-DV-027`）。
   - `password-login` — 密码登录：`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL`（迁移 `20261231131429_AddUserPasswordHash`，**经项目负责人批准**）；注册必须设置密码（6–64 位），登录与后台登录必须校验密码（PBKDF2-HMAC-SHA256 带随机盐摘要，错误统一提示「登录账号或密码错误。」）；启动种子为存量无密码账号写入初始密码 `123456`（`Security:DefaultUserPassword` 可覆盖，已有密码不覆盖）；前端登录页/注册页增加密码与确认密码（**已完成**，MODIFIED `REQ-AUTH-004` + ADDED `REQ-AUTH-013`）。
   - `driver-certificate-driver-selection` — 司机证件新增时选择所属司机：新增 `GET /api/drivers/mine`（`IDriverManagementService.GetListByUserIdAsync`，本人全部司机档案含已注销、最新在前）；司机证件页新增「所属司机」下拉（本人全部档案、默认最新未注销档案、切换后按所选档案加载证件），新增证件弹窗选择所属司机（仅未注销档案）并按所选 `driverId` 关联创建，已注销档案只读；无数据库结构变更；新增集成测试 2 项（**已完成**，MODIFIED `REQ-DV-004` + ADDED `REQ-DV-028`）。
   - `admin-data-lists` — 后台用户、司机与订单列表：后端新增三个后台只读列表接口 `GET /api/admin/users`（`RBAC_MANAGE`，关键字按完整登录身份 HMAC 精确匹配，身份仅脱敏展示）、`GET /api/admin/drivers`（`DRIVER_AUDIT`，含已注销档案，展示当前状态/审核状态/状态更新时间 `Drivers.UpdatedAt`/`rowVersion`，状态变更复用 `PUT /api/drivers/{driverId}/platform-status`）、`GET /api/admin/deals`（`DEAL_MANAGE`，一期「订单」即成交记录 `FreightDeals`）；前端新增 `/admin/users`、`/admin/drivers`、`/admin/deals` 页面并接入后台菜单与索引；新增集成测试 9 项；无新迁移（**已完成**，ADDED `REQ-AUTH-014`、`REQ-DV-029`、`REQ-DEAL-113`、`REQ-ADMIN-FE-009`）。
   - `admin-driver-detail` — 后台司机详细操作：后端新增 `GET /api/admin/drivers/{driverId}`（`DRIVER_AUDIT`），返回司机档案字段、所属用户摘要（含脱敏登录身份）与名下全部证件（按 `DriverId` 精确过滤、当前版本在前，无证件为空列表）；前端司机列表操作列新增「详细」按钮，弹窗展示司机信息与证件信息，无证件时明确展示「暂时无」，并校验返回详情与所选司机一致、丢弃过期响应；新增集成测试 3 项；无新迁移（**已完成**，ADDED `REQ-DV-030`、`REQ-ADMIN-FE-011`）。
   - `freight-publishing-adjust` — 货源货物类型、地区选择与自行上架调整：`Freights.CargoType` 改为选填文本 `NVARCHAR(50) NULL`（迁移 `20261231170712_ChangeFreightCargoTypeToText`，差异报告第 15 节经批准）；起点/终点省、市编码改为下拉选择题（`regions.ts` 34 个省级行政区与下属地级行政区 6 位代码，字段名不变）；取消管理员审核，发布人本人通过 `PUT /api/freights/{freightId}/status`（`targetStatus=3`）自行上架（草稿/下架/待审核 → 招募中，暂停 → 恢复；审核状态置通过、首次写 `PublishedAt`、写入上架历史）；移除提交审核/通过/拒绝/待审核分页端点与后台货源审核页；新增/调整集成测试（**已完成**，MODIFIED `REQ-FREIGHT-002/004/011/012/013` + ADDED `REQ-FREIGHT-034/035/036`、`REQ-ADMIN-FE-012`）。
   - `vehicle-certificate-audit` — 车辆证件审核链路与后台审核页：`VehicleCertificateService` 补齐提交审核、通过/拒绝与待审核分页（`VEHICLE_AUDIT` 权限、`ACCESS_DENIED` 失败审计、拒绝必填意见、`RowVersion` 并发），`VehicleCertificateController`（`api/vehicle-certificates` 九个端点），被拒绝证件修改后清空审核字段；前端后台审核面板 `VehicleCertificateAuditPanel.vue`、后台「车辆证件审核」标签页与车主端「车辆证件」管理页 `VehicleCertificatesView.vue`（路由 `/vehicles/certificates`，同日补齐）；**已完成**，MODIFIED `REQ-DV-009` + ADDED `REQ-DV-031/032/033`、`REQ-ADMIN-FE-013`。
   - `driver-audit-auto-approve-toggle` — 司机档案审核开关：系统配置键 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`（后台「系统配置」页管理），**默认关闭（自动审核通过）**——提交事务内自动置已通过 + 固定意见「无需人工审核，系统自动通过」（审核人空）；取值 true 恢复人工审核流程；`GET api/driver-audits/toggle` 与一键 `POST api/driver-audits/auto-approve-pending`（开关开启时 400、写 `DRIVER_AUDIT_AUTO_APPROVE` 审计）；后台司机审核面板提示条与一键按钮；**已完成**，MODIFIED `REQ-DV-003`，ADDED `REQ-INFRA-014`。
   - `driver-certificate-audit-auto-approve-toggle` — 司机证件审核开关：系统配置键 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`（后台「系统配置」页管理），**默认关闭（自动审核通过）**——提交事务内自动置已通过 + 固定意见「无需人工审核，系统自动通过」（审核人空）；取值 true 恢复人工审核流程（提交进入待审核）；`GET api/driver-certificates/toggle`（含当前待审核数量）与一键 `POST api/driver-certificates/auto-approve-pending`（仅处理当前版本待审核证件、开关开启时 400、写 `DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计）；后台司机证件审核面板提示条与一键按钮、司机端提交后自动通过提示；**已完成**，ADDED `REQ-DV-037`、`REQ-INFRA-020`。
   - `vehicle-audit-auto-approve-toggle` — 车辆资料与车辆证件审核开关：系统配置键 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED`、`VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`），**默认关闭（自动审核通过）**——提交车辆资料/车辆证件自动通过（固定意见「无需人工审核，系统自动通过」、审核人空；车辆资料写 Approved 审核记录），取值 true 恢复人工审核；`GET api/vehicle-audits|vehicle-certificates/toggle` 与一键 `POST .../auto-approve-pending`（`VEHICLE_AUDIT`，车辆资料仅未注销待审核、车辆证件仅当前版本待审核，开关开启时 400，写 `VEHICLE_AUDIT_AUTO_APPROVE` / `VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计）；后台「审核管理」页内「审核开关」控制区（`SYSTEM_CONFIG_MANAGE`，集中切换司机/车辆四个开关，写入复用系统配置接口）；车辆与车辆证件审核面板提示条与一键按钮、车主端提交后自动通过提示；**已完成**，ADDED `REQ-DV-038/039`、`REQ-INFRA-023/024`、`REQ-ADMIN-FE-014`。
   - `quotation-guidance-and-cert-auto-void` — 报价资格反馈与司机证件老版本自动作废：资格判定每检查项新增 `Guidance` 指引与 `ExpiringCertificates` 到期提醒，报价被拒消息聚合失败项与指引；换发时老版本待审核自动作废为已拒绝并写入固定意见「提交新版本，老版本自动作废」；前端货源详情页资格明细对话框、司机证件页「系统自动」标注；**已完成**，ADDED `REQ-QUOTATION-016`、`REQ-DV-035`，MODIFIED `REQ-DV-005`。
   - `admin-driver-certificate-audit` — 后台司机证件审核模块：`AdminQueryService` 新增 `GetDriverCertificatesPageAsync`（`GET /api/admin/driver-certificates`，`DRIVER_AUDIT` 权限与 `ACCESS_DENIED` 失败审计；司机姓名模糊、手机号完整号码 HMAC 精确匹配、证件状态与时间范围筛选、排序分页），前端 `DriverCertificateAuditPanel.vue` 与后台「司机证件审核」标签页（列表/详情预览与审核记录/通过/拒绝，拒绝必填意见）；审核复用既有 `api/driver-certificates` 端点；**已完成**，ADDED `REQ-DV-034`、`REQ-ADMIN-FE-014`。
   - `admin-freight-and-file-pages` — 后台货源列表（含操作列）与文件管理独立页面：后端新增 `GET /api/admin/freights`（`FREIGHT_AUDIT` 权限 + `FREIGHT`/`ACCESS_DENIED`/`FREIGHT` 失败审计；关键字匹配货源编号/标题/货物名称/货主昵称、货源状态与审核状态筛选、白名单排序分页；列表项不含地址/联系人/电话/密文，返回 `rowVersion` 仅用于状态变更并发控制）与 `PUT /api/admin/freights/{freightId}/status`（`FREIGHT_AUDIT` 权限 + `PLATFORM_ADMIN` 角色双重校验，仅支持上架（含暂停恢复）与下架，写 `FREIGHT_STATUS_CHANGE`/`ACCESS_DENIED` 审计，`rowVersion` 并发冲突 409）；`GET /api/rbac/me/permissions` 新增返回 `roleCodes`；前端 `/admin/freights` 货源列表页（末尾固定「操作」列：查看详情弹窗与按状态展示的「上架」/「恢复上架」/「下架」，已过期/已成交显示「不可操作」，非平台管理员或过期货源禁用并提示）与 `/admin/files` 文件管理页（复用既有 `GET /api/files`、下载与逻辑删除接口：分类/状态/上传人 ID 筛选、下载、二次确认删除，已删除只读、存储异常仅可删、无上传入口）；`AdminLayout` 菜单与 `AdminIndexView` 入口同步；新增集成测试 4 项；无新迁移、无新权限码；**已完成**，ADDED `REQ-FREIGHT-037/038`、`REQ-ADMIN-FE-015/016/017`。
9. `docs/openspec/docs/` 下全部配套文档，尤其 `08-已知限制与待验证事项.md`（逐项记录已完成/待完成边界）。
10. `docs/openspec/docs/09-AI开发交接指南.md` — 文档优先级与冲突处理规则。
11. `docs/database/sql/01_城际物流平台_V1.0_完整建库脚本_R3.1.sql`、`02_建库后结构核验.sql`、`03_EF模型与基线结构比对.sql` — 必须实际读取建库脚本全文。
12. `docs/database/tables/DB13_系统基础设施/`（`23_FileRecords.md`、`24_SystemConfigurations.md`、`25_AuditLogs.md`）与 `DB03_角色权限/`（RBAC 权限判定与管理已在此落地）。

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
- **2026-12-31 经项目负责人批准（`driver-reregistration`）**：`Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 删除，改为过滤唯一索引 `UX_Drivers_UserId_Active ON dbo.Drivers(UserId) WHERE DriverStatus <> 3`（迁移 `20261231113100_DriverReregistration`）；R3.1 建库脚本未改动，该 1 处为经批准差异（差异报告第 13 节）。
- **2026-12-31 经项目负责人批准（`password-login`）**：`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL`（迁移 `20261231131429_AddUserPasswordHash`）；R3.1 建库脚本未改动，该 1 处为经批准差异（差异报告第 14 节）。
- **唯一保留的已知差异**：66 个默认值约束的命名（基线 `DF_Table_Column` vs EF 自动 `DF__Table__Column__hash`），取值语义等价，**已确认接受**，不再作为待办。
- 本地保留验证库 `CityRelay_R31_Verify`，可复查，可随时删除。
- 任何对 R3.1 脚本的修订都必须按 AGENTS.md 要求提供修改原因、业务影响、兼容性、迁移与回滚方案。

## 五、技术栈

后端：C# / .NET 10 / ASP.NET Core Web API / EF Core 10.0.16（Microsoft.EntityFrameworkCore.SqlServer）。

前端：Vue 3 / TypeScript / Element Plus / Pinia / Vue Router / Vite（`src/cityrelay-web`，首期已落地；开发环境 Vite 将 `/api` 与 `/health` 代理到 `http://localhost:5237`，未改后端 CORS）。

部署：前后端本地 Docker（`src/CityRelay.WebApi/Dockerfile` + `src/cityrelay-web/Dockerfile` + 根目录 `docker-compose.yml`）。后端经宿主机 `dotnet publish -c Release -o publish` 生成发布产物后构建运行镜像（`Production`，`Database__ApplyMigrationsOnStartup=true`，`.env` 注入连接串与安全密钥且不入库）；前端经宿主机 `npm run build` 生成 `src/cityrelay-web/dist/` 后由 `nginx:1.27-alpine` 镜像托管并反向代理 `/api/` 与 `/health` 到 `cityrelay-api:8080`。统一入口 `http://localhost:8080`，后端直连 `5237` 保留给 Vite 开发代理与接口调试。

架构：前后端分离、模块化单体、Clean Architecture 风格。src 下分 `CityRelay.Domain` / `CityRelay.Application` / `CityRelay.Infrastructure` / `CityRelay.WebApi` / `CityRelay.UnitTests` / `CityRelay.IntegrationTests` / `cityrelay-web`。

依赖方向：`WebApi → Infrastructure → Application → Domain`（`Infrastructure` 同时直接引用 `Domain`）。单一主 `CityRelayDbContext`。

## 六、OpenSpec 纪律（已通过校验）

- OpenSpec 根目录为 `docs/openspec/`（含 `config.yaml`），CLI 2.2.0。校验命令在该目录执行：`openspec validate --all --strict`，当前 **35/35 通过（9 个基线 spec + 26 个活跃变更），0 失败**；`admin-write-operations` 已归档（`changes/archive/2027-01-01-admin-write-operations/`）。
- 基线 spec 格式：`## Purpose` + `## Requirements`，需求为 `### Requirement: REQ-XX-NNN 名称`，每条需求至少一个 `#### Scenario:`（WHEN/THEN/AND）。修改时保持此格式与 REQ 编号。
- 行为或架构变更必须走变更流程：在 `changes/<change-name>/` 建 `proposal.md`、`tasks.md`、`specs/<capability>/spec.md` delta（必要时补 `design.md`）；完成后再归档并入基线，**不得直接改写基线规范**。
- 变更的 `tasks.md` 勾选状态必须与真实代码和测试证据一致。

## 七、当前真实进度（截至 2027-01-01 复核）

**已完成并已实测验证：**

1. **数据库层完全对齐**：25/25 张表实体与 EF Core Fluent API 配置落地；结构差异归零（2026-12-31 `driver-reregistration` 经批准将 `Drivers.UserId` 唯一约束替换为过滤唯一索引 `UX_Drivers_UserId_Active WHERE DriverStatus<>3`，见差异报告第 13 节；`password-login` 经批准为 `Users` 新增 `PasswordHash VARBINARY(512) NULL`，见差异报告第 14 节）；初始 Migration 已实际执行并逐项比对通过；`dotnet ef migrations has-pending-model-changes` 无待变更。
2. **枚举体系**：`src/CityRelay.Domain/Enums/` 下共 **30 个**业务枚举，其中 **28 个**已改为 `: byte` 底层（库结构仍为 `TINYINT`/`BIT` 不变）。2026-12-30 随 `auth-profile-and-vehicle-audit` 补建 12 个；2026-12-31 随 DB07 将 `QuotationStatus`、`QuotationActionType` 一并枚举化，随 DB08 将 `FreightDealStatus` 枚举化并新建 `FreightDealActionType`。**仅剩 2 个为 `int` 底层、靠 `.HasConversion<byte>()` 落库**：`VehicleAuditStatus`、`VehicleType`。
3. **认证与安全**：`AuthService`（注册/登录/Refresh Token 轮换/重放防护/退出）+ `SecurityCryptoService`（HMAC-SHA256 检索摘要、AES-256-GCM 加密、SHA-256 Token 哈希、HS256 JWT 签发）+ `AuthController`。**密码登录（2026-12-31）**：`PasswordHasher`（PBKDF2-HMAC-SHA256、16 字节随机盐、100,000 次迭代、固定时间比较，摘要 53 字节 = 版本 1 + 迭代次数 4 + 盐 16 + 密钥 32）；注册校验密码 6–64 位并写入 `Users.PasswordHash`；登录/后台登录校验密码（缺失「请输入登录密码。」、错误或未设密码「登录账号或密码错误。」），后台权限校验在密码校验之后；`UserPasswordSeeder` 启动时为 `PasswordHash IS NULL` 的存量账号写入初始密码 `123456`（`Security__DefaultUserPassword` 可覆盖，已有密码不覆盖、幂等），程序在 RBAC 种子之后以独立作用域执行，失败仅记日志不阻断启动。**JWT Bearer 中间件已接入 `Program.cs`**（校验参数与签发参数同源于 `JwtTokenValidationFactory`，限定 HS256）；默认授权策略要求已认证用户，注册/登录/刷新/健康检查显式匿名；`AccountStatusMiddleware` 使禁用或注销账户的既有令牌立即失效。
4. **用户资料与登录身份**：`IUserProfileService` / `UserProfileService` 实现资料查询与修改、登录身份绑定与解绑（至少保留一个身份）、账户注销（撤销全部会话但保留身份绑定，避免同一身份重复注册账户）。
5. **车辆管理**：`VehicleManagementService`（创建/修改/分页查询/禁用/注销，RowVersion 并发控制 + 未结束授权拦截）、`VehicleCertificateService`（证件版本管理、`IsCurrent`、提交审核、审核通过/拒绝与待审核分页，`VEHICLE_AUDIT` 权限与 `ACCESS_DENIED` 失败审计）、`VehicleCertificateController`（`api/vehicle-certificates` 九个端点：新增、修改、换发、提交审核、待审核分页、通过、拒绝、详情、按车辆查询）、`VehicleAuditService`（提交/通过/拒绝/待审核分页/审核历史，车辆状态更新与审核历史新增同事务提交）。车辆控制器已落地，`WeatherForecastController` 模板残留已清理。
6. **司机车辆授权**：`DriverVehicleAuthorizationService`（Serializable 事务 + `sp_getapplock` 锁资源 `DriverVehicle:{driverId}:{vehicleId}`、半开区间 `[StartAt, EndAt)`）。
7. **司机管理（DB04）**：司机档案管理（建立/查询/修改/状态变更，同一用户最多一份未注销档案、唯一 `DriverNo`；**2026-12-31 起注销后可重新建立独立新档案**，旧注销档案保留为历史、新档案新 `DriverNo` 且正常/未提交；当前档案与资格判定取最新档案；修改强制重置审核状态并清除审核痕迹）、司机资料审核（提交/通过/拒绝/待审核分页/审核历史，重新提交使用独立 `Resubmitted` 动作；待审核列表排除已注销档案且拒绝审核已注销档案）、司机证件管理（新增/修改/换发新版本/提交审核/通过/拒绝/版本列表，证件号 AES-256-GCM 密文 + HMAC 摘要查重，换发保留旧版本不改写其审核结果）、司机资格判定（账户状态、档案存在性、司机状态、审核状态、必要证件逐项依据；以最新档案为准）。多档案后：指定司机货源可见性仅按当前未注销档案判定；本人报价与成交历史按该用户全部司机档案查询；`GetListByUserIdAsync`（`GET api/drivers/mine`）返回本人全部司机档案（含已注销，最新在前），供司机证件页选择所属司机
8. **货源管理（DB06）**：货源档案管理（发布/查询/修改/状态变更，唯一 `FreightNo`、初始版本 1、状态草稿、敏感字段密文存储、修改采用全量替换语义且敏感字段未携带时保留原值、修改后强制重置审核状态）、货源资料审核（提交/通过/拒绝/重新提交/待审核分页/审核历史，拒绝强制校验意见非空，审核记录留存动作发生时的货源版本）、指定司机名单（公开可见货源拒绝维护名单、司机不存在或已注销拒绝添加、不可重复添加、指定司机模式名单为空拒绝提交审核）、货源附件（校验文件存在/分类/状态/归属、同一货源不可重复关联、移除只解关联不删文件本体）、货源浏览与可见性（三种可见范围、指定司机名单内优先排序、司机仅可见起点地址与装货联系电话）、货源版本与旧报价失效（修改影响报价条件字段时递增 `FreightVersion`，同事务失效旧版本未完成报价并写入报价历史）。
9. **报价与议价（DB07）**：司机提交报价（复用 `IDriverQualificationService` 判定司机资格、校验车辆状态与审核、他人车辆须有有效授权、货源须招募中且审核通过且未过期、指定司机模式须在名单内、金额按定价模式校验、币种须与货源一致、快照固化、重复有效报价由过滤唯一索引拦截并转为可读错误；提交在事务内先锁定货源行并二次校验，防止与接受报价并发）、修改报价金额（状态保持待确认）、货主发起议价（状态推进到议价中，**不改写报价金额**，议价金额只存于历史）、司机还价（状态保持议价中）、司机接受货主议价金额（金额改写为议价金额，状态回到待确认，议价轮次不递增）、货主接受（版本一致性 + 跨表资格复检）、货主拒绝、司机撤回、报价详情与列表查询、报价历史查询。`QuotationStatus` 与 `QuotationActionType` 已 `: byte` 枚举化。
10. **撮合成交记录（DB08）**：
    - 接受事务补完（`QuotationManagementService.AcceptAsync`）：按「货源行 → 报价行」`UPDLOCK, ROWLOCK` 加锁后，同一 `ReadCommitted` 事务内完成：报价 1/2 → 已接受（3）并写报价历史 → 创建 `FreightDeals`（含完整快照，地址密文副本）→ 写成交首条历史（序号 1）→ 报价推进已成交（7）并写系统成交历史（`SystemDealCompleted`，操作人=系统）→ 失效同货源其他未完成报价（置已失效 6，逐条写 `SystemInvalidated` 报价历史）→ 货源状态改为已成交（7）。唯一约束冲突（2601/2627）转为可读错误。
    - 解除与取消（`IFreightDealService` / `FreightDealService`）：申请解除（货主或成交司机任一方，原因必填，状态 1 → 2）、确认解除（管理员，原因必填，2 → 3，写关闭字段并清空申请字段）、拒绝解除（管理员，原因必填，2 → 1，清空申请字段、历史保留）、管理员取消（管理员，状态 1 或 2 均可，→ 4，写关闭字段并清空申请字段）。字段一致性严格遵循 `CK_FreightDeals_CloseFields`。
    - 查询与可见性：成交详情、按货源查询、成交历史（按序号升序）；详情与历史仅货源发布人与成交司机可见。
    - 历史与枚举：`FreightDealWriter` 以 `UPDLOCK, ROWLOCK` 锁定成交主记录后分配序号（禁止无锁 `MAX+1`）；`FreightDealStatus` 改为 `: byte`、新建 `FreightDealActionType`、`FreightDealRecord` 的 `ActionType`/`PreviousDealStatus`/`CurrentDealStatus` 强类型化，EF 模型快照零变化。
    - 解除或取消后货源**保持已成交（7）**，不自动重新开放；成交后货源 `FreightVersion` **保持不变**（成交记录复合外键引用该版本）。
11. **文件与审计（DB13）**：
    - 文件管理（`IFileService` / `FileService` + `IFileStorage` / `LocalFileStorage`）：上传（分类开放判定 → 原始文件名归一化 → 操作人有效性 → 流式限长 → 魔数识别 JPEG/PNG/WebP/PDF → 分类白名单 → 声明 MIME 一致 → 扩展名匹配）、`{分类目录}/{yyyy}/{MM}/{FileNo}{扩展名}` 落盘与越界拒绝、元数据与 SHA-256 同事务、保存失败尽力清理物理文件；详情/列表（普通用户强制本人范围，后台可按上传人筛选）/内容读取（状态 2/3 拒绝，物理缺失或 IO 异常标记 `StorageError` 并写失败审计）/逻辑删除（引用检查 `Users.AvatarFileId`、`DriverCertificates`、`VehicleCertificates`、`FreightAttachments`）。
    - 系统配置（`ISystemConfigurationService` / `SystemConfigurationService`）：创建/修改仅平台管理员，查询为管理员或审核员；键名 `^[A-Z][A-Z0-9_]*$`；秘密凭据双检测拦截；唯一冲突 2601/2627 转可读错误；修改以 `RowVersion` 并发控制。
    - 审计日志（`AuditLogWriter` / `AuditLogService`）：`Add()` 随业务变更同事务提交，`WriteAsync()` 仅用于无挂起变更的失败审计；`IRequestContext`（TraceId/ClientIp/UserAgent）；主体校验（系统操作 `ActorUserId` 必空，非系统必 >0）、摘要脱敏与 1000 字符截断；`CityRelayDbContext` 重写 `SaveChanges`/`SaveChangesAsync` 对 `AuditLog` 的 `Modified`/`Deleted` 抛异常（只增保护）；查询需管理员或审核员，支持模块/动作/资源/操作人/操作人类型/结果/时间区间筛选与分页（`CreatedAt DESC, Id DESC`）。
    - 成交审计接入：`QuotationManagementService.AcceptAsync` 写 `DEAL_CREATE`，`FreightDealService` 四类状态变更各写对应审计（`FREIGHT_DEAL` 资源，关闭 `REQ-DEAL-013` 遗留）。
    - 枚举与常量：`FileStatus.Archived` 更名 `StorageError`（值 3 不变）；新增 `AuditLogCodes`、`FileRules`、`SystemConfigurationRules`、`AuditLogRules`、`PlatformRoleAuthorization`；`PlatformRoleCodes` 与 `DomainValidationLimits` 已接入业务代码。
    - 遗留 5 项见 `changes/file-config-audit-service/tasks.md` 第 8 节（RBAC 权限码、对象存储适配、短期签名地址、物理文件与数据库无分布式事务、前端界面；其中 RBAC 权限码已由第 12 条变更关闭）。
12. **后台 RBAC 权限判定与管理（DB03）**：
    - 权限码与默认映射：`PlatformPermissionCodes` 定义 8 个模块级权限码（`VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`SYSTEM_CONFIG_MANAGE`、`AUDIT_LOG_VIEW`、`RBAC_MANAGE`）；`RbacRules` 定义默认权限与默认角色（`PLATFORM_ADMIN` 全部 8 个，`PLATFORM_AUDITOR` 6 个，不含系统配置与 RBAC 管理），以及编码/名称/说明规范化。
    - 判定链：`PlatformRoleAuthorization.HasPermissionAsync` 沿 `UserRoles → Roles(IsEnabled = Enabled) → RolePermissions → Permissions(IsEnabled = true 且 PermissionCode 匹配)` 判定；`HasAnyPermissionAsync` 判断是否存在任一启用权限（供后台专用登录 `AdminLoginAsync` 使用，无权限抛 `UnauthorizedAccessException`，控制器映射 403，不创建会话）；`EnsureActiveOperatorAsync` 校验操作人账户存在且状态正常。删除 `HasAnyRoleAsync` 与 `IsPlatformBackendAsync`；保留 `IsPlatformAdminAsync` 用于文件删除双重条件。
    - 启动种子：`RbacSeeder.SeedAsync` 幂等补齐默认角色、权限与默认映射（映射仅在角色首次创建时写入，已撤销的映射重启不回填）；`Rbac:BootstrapAdminUserIds`（环境变量 `Rbac__BootstrapAdminUserIds`）指定首个管理员（用户须已存在，写 `ActorType = System` 审计）。`Program.cs` 在构建应用后以独立作用域执行，失败仅记录错误日志不阻断启动。
    - 管理接口：`IRbacService` / `RbacService`（14 个方法）与 `RbacController`（`api/rbac`，15 个端点：角色查询/创建/修改/启停、权限查询/创建/修改/启停、角色权限查询/分配/撤销、用户角色查询/分配/撤销、当前用户有效权限码查询 `GET api/rbac/me/permissions`，返回 `permissionCodes` 与启用角色编码 `roleCodes`）。除 `me/permissions` 仅要求已登录且账户正常外，其余全部要求 `RBAC_MANAGE`，拒绝写 `RBAC` 模块失败审计（使用目标动作编码而非 `ACCESS_DENIED`）；角色修改与启停以 `RowVersion` 并发；成功写操作与审计同事务提交。
    - 业务接口收口：三类审核与司机证件审核（`VEHICLE_AUDIT` / `DRIVER_AUDIT` / `FREIGHT_AUDIT`）、成交处置（`DEAL_MANAGE`）、文件访问（`FILE_MANAGE`）、系统配置查询与写入（`SYSTEM_CONFIG_MANAGE`）、审计查询（`AUDIT_LOG_VIEW`）改为权限码判定，拒绝时写入各模块 `ACCESS_DENIED` 失败审计；文件删除他人文件要求「启用 `PLATFORM_ADMIN` 角色 且 `FILE_MANAGE`」双重条件；系统配置查询已收紧为仅 `SYSTEM_CONFIG_MANAGE`。
    - 司机平台侧状态：`IDriverManagementService.ChangeStatusByPlatformAsync` 与 `PUT api/drivers/{driverId}/platform-status`，仅支持禁用与恢复正常，要求 `DRIVER_AUDIT`、校验 `RowVersion`、写 `DRIVER_STATUS_CHANGE` 审计；用户侧自助入口继续拒绝这两类状态。
    - 遗留见 `changes/rbac-permission-enforcement/tasks.md` 第 8 节（前端菜单/按钮权限、权限判定无缓存、角色与权限不支持删除、报价资源权限）。
13. **测试基线**：单元测试 **134/134 通过 0 失败 0 跳过**（含 `PasswordHasherTests` 4 项）；集成测试 **398/398 通过 0 失败 0 跳过**（2027-01-01 货源列表操作列阶段全量复跑，24m09s；较上轮 394 新增 4 项：`AdminFreightServiceTests` 上架/恢复上架/下架与历史审计、审核员与普通用户 403 并写失败审计、非法状态与缺失数据校验、参数与并发冲突校验，并补充 `AdminQueryServiceTests` 列表 `rowVersion` 与 `RbacServiceTests` `roleCodes` 断言，定向 30/30 通过）。此前 **394/394 通过 0 失败 0 跳过**（2027-01-01 后台货源列表与文件管理页面阶段全量复跑，23m21s）；本轮新增 3 项：`AdminQueryServiceTests` 货源列表（字段与筛选排序分页、审核员允许与普通用户拒绝并写失败审计、非法参数校验），后台查询定向 15/15 通过。此前 391/391 通过 0 失败 0 跳过（2027-01-01 车辆审核开关阶段全量复跑，24m08s；车辆审核开关阶段新增 13 项：`VehicleAuditServiceTests` 车辆资料开关 6 项、`VehicleCertificateAutoApproveToggleTests` 车辆证件开关 7 项，定向 42/42 通过——车辆审核 14 + 车辆证件审核 21 + 车辆证件开关 7）；更早 **378 通过 / 0 失败 / 0 跳过**（总计 378；较上轮 371 项新增 7 项：`DriverCertificateServiceTests` 司机证件审核开关 7 项——默认自动通过、被拒绝重提自动通过、开关开启进入待审核、开关状态与待审核数量随配置切换、一键自动通过仅处理当前版本待审核并写审计、开关开启一键 400、无权限 403 且写失败审计；既有 4 项显式播种开关配置适配；更早较 365 新增 6 项：司机审核开关 6 项；更早较 360 新增 5 项：资格反馈 Guidance 2 项、换发自动作废 2 项、报价被拒消息聚合 1 项；更早新增 `DriverCertificateAuditQueryTests` 10 项与 `VehicleCertificateAuditTests` 21 项：提交审核状态流转与审核信息清空、非本人/已通过/历史版本/禁用车辆/非法 `rowVersion` 拒绝、过期 `rowVersion` 并发冲突、审核通过/拒绝记录审核人与意见、拒绝缺少意见被拒、非待审核/历史版本/证件不存在/审核人禁用被拒、无 `VEHICLE_AUDIT` 权限拒绝且写 `VEHICLE`/`ACCESS_DENIED` 失败审计、被拒绝后修改清空审核字段、待审核分页与权限/参数校验；车辆证件定向 73/73（原有 52 + 新增 21）；含认证链路、车辆、用户资料、JWT 管道 6 项、司机模块、货源模块、报价模块、成交模块、DB13 文件/系统配置/审计/成交审计、DB03 RBAC、后台专用登录 6 项、后台查询 22 项（12+10））。
14. **前端基线**：`src/cityrelay-web` 的 `npx vue-tsc --noEmit -p tsconfig.json` 0 错误；`npm run build` 成功（产物 `dist/`，含货源发布/编辑页货物类型选填文本与省市编码下拉联动、货源详情与我的货源「上架」入口、后台审核页车辆/司机资料与车辆/司机证件审核标签页、后台审核管理页「审核开关」控制区、车主端「车辆证件」管理页、货源详情资格明细对话框、后台司机/车辆审核与司机/车辆证件审核面板开关提示条与一键按钮、车主端车辆资料与证件提交自动通过提示、司机端证件提交自动通过提示、后台货源管理 `/admin/freights`（含操作列与货源详情弹窗）与文件管理 `/admin/files` 独立页面；2027-01-01 货源列表操作列阶段复跑，11.58s，产物 `AdminFreightsView-lWTj-fhm.js` 12.90 kB）；后端 http 5237 + Vite 5173 冒烟通过（首页 200、`/health` 经代理 200、`/api/vehicles` 与 `/api/rbac/roles` 未认证 401、空登录请求 400）。前端工程为独立 npm 工程，不纳入 `CityRelay.sln`。
15. **本地 Docker 部署（2026-12-31）**：后端 `src/CityRelay.WebApi/Dockerfile`（基于 `mcr.microsoft.com/dotnet/aspnet:10.0`，复制宿主机 `publish/`，`cityrelay` 非 root 用户，8080 端口）、根目录 `docker-compose.yml`（`cityrelay-api`，`5237:8080`，`env_file: .env`，命名卷 `cityrelay-files`，健康检查，`host.docker.internal:host-gateway`）、`.env.example`、`.dockerignore`（白名单仅 `publish/`）；`Program.cs` 增加 `Database:ApplyMigrationsOnStartup`（默认关闭，开启时在 RBAC 种子之前 `MigrateAsync`，失败终止启动）。容器实测：迁移 `20261230091620_InitialCreate` 应用、RBAC 种子写入（2 角色 / 8 权限 / 14 映射）、`/health` 200、未认证 401、普通用户访问 `/api/rbac/roles` 403、配置 `RBAC_BOOTSTRAP_ADMIN_USER_IDS` 后管理员访问 `/api/rbac/roles` 200（返回 `PLATFORM_ADMIN` 与 `PLATFORM_AUDITOR`）。
16. **前端容器化与 Nginx 反向代理（2026-12-31）**：`src/cityrelay-web/Dockerfile`（`nginx:1.27-alpine`，复制 `dist/` 与 `nginx/default.conf`，暴露 80）、`src/cityrelay-web/nginx/default.conf`（静态托管、SPA 路由回落、`/api/` 与 `/health` 反向代理到 `cityrelay-api:8080`、Docker DNS `127.0.0.11` 动态解析、`client_max_body_size 12m`、`/assets/` `expires 7d`、`index.html` `expires -1`、gzip、基础安全头）、`src/cityrelay-web/.dockerignore`（白名单 `dist/` 与 `nginx/`）；`docker-compose.yml` 新增 `cityrelay-web`（`8080:80`，`depends_on` 后端健康，`wget` 健康检查），后端 `5237:8080` 保留。统一入口实测：`/` 200、`/login` 与 `/vehicles/1` 回落 200、`/assets/*` 缓存头与 gzip 与安全头、`/health` 200、未认证 401、经代理注册登录 200、携带令牌 `/api/vehicles` 200、普通用户 `/api/rbac/roles` 403、经代理 multipart 上传 PNG 200 且下载一致（保留 `Content-Disposition`）、13 MB 上传 413。
17. **后台管理前端页面与权限码入口（2026-12-31）**：后端新增 `MyPermissionsDto`、`IRbacService.GetMyPermissionsAsync` 与 `GET api/rbac/me/permissions`（启用角色 + 启用权限，仅要求账户正常，不写审计）；前端 `stores/auth.ts` 增加权限码加载（并发去重）与 `hasPermission`/`hasAnyPermission`，登录态切换时重置；后台路由替换占位页为 `AdminIndexView`（按权限跳转）、`AdminAuditView` + 车辆/司机审核面板 + 车辆证件审核面板（待审核分页、通过/拒绝、拒绝必填意见、司机禁用/恢复正常；货源审核面板已于 2027-01-01 移除；车辆证件审核标签页要求 `VEHICLE_AUDIT`）、`AdminRbacView`（角色/权限/用户角色）、`AdminConfigView`、`AdminAuditLogView`（多条件筛选与详情）；容器重建后经统一入口验证：管理员 `/api/rbac/me/permissions` 返回 8 个权限码、各后台接口 200，普通用户权限码为空且后台接口 403，未认证 401，`/admin/*` 路由回落 200。
18. **后台管理独立登录与页面隔离（2026-12-31）**：后端 `PlatformRoleAuthorization.HasAnyPermissionAsync`（启用角色 + 启用权限任一）、`IAuthService.AdminLoginAsync` / `AuthService` 与 `POST api/auth/admin/login`（成功 200、无后台权限 403 且不创建会话/不更新登录时间、身份不存在或账户不可用 400；普通登录不受影响），集成测试 `AdminLoginIntegrationTests` 初期 5 项，2026-12-31 随密码登录改造为带密码校验并新增密码错误用例（共 6 项）。前端新增 `views/admin/AdminLoginView.vue`（独立登录页 `/admin/login`，调用 `adminLoginApi`，无注册入口，支持 `forbidden` 提示与 `redirect`）、`layouts/AdminLayout.vue`（仅后台菜单，按权限码显示；退出登录回 `/admin/login`）；`stores/auth.ts` 新增 `adminLogin` 与 `hasAdminAccess`；路由 `/admin/login` 与独立 `/admin` 布局路由组，`/admin/**` 守卫要求登录且具备后台权限（未登录跳 `/admin/login?redirect=`，已登录无权限跳 `/admin/login?redirect=&forbidden=1`，管理员访问 `/admin/login` 进 `/admin`）；普通端 `AppLayout` 移除后台菜单与 `loadPermissions` 调用，普通端路由不含任何 `/admin/**`；`http.ts` 后台登录端点不参与刷新重试，`/admin` 路径登录失效跳转 `/admin/login`。容器重建后经 `http://localhost:8080` 验证：后台登录管理员 200、普通用户 403、未知身份 400；管理员权限码 200（8 项）、`/api/rbac/roles` 200；普通登录入口对普通用户与管理员均 200；`/admin`、`/admin/login` 及四个后台子路由回落 200。**后台统一入口：`http://localhost:8080/admin`（独立登录页 `/admin/login`）。**
19. **司机注销后重新建立档案（2026-12-31）**：`Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 调整为过滤唯一索引 `UX_Drivers_UserId_Active WHERE DriverStatus<>3`（迁移 `20261231113100_DriverReregistration`，经项目负责人批准）；`CreateAsync` 仅在存在未注销档案时拒绝，注销后创建新档案（新 `DriverNo`、`Normal`、`NotSubmitted`，旧档案保留为历史且不可修改）；`GetByUserIdAsync` 与 `DriverQualificationService` 取最新档案；`FreightBrowseService` 指定司机可见仅按当前未注销档案判定；`QuotationManagementService.GetByFreightAsync` / `FreightDealService.GetByFreightAsync` 按该用户全部司机档案过滤本人报价/成交历史；`DriverAuditService` 待审核列表排除已注销档案并拒绝审核；前端 `DriverProfileView` 注销态新增「重新建立司机档案」弹窗（调用 `POST /api/drivers`，成功后刷新档案与审核历史）并隐藏修改按钮，`DriverCertificatesView` 注销态提示并禁用新增/修改/提交/换发；新增集成测试 10 项（司机管理 4、资格 2、审核 1、浏览 1、报价 1、成交 1）。
20. **密码登录（2026-12-31）**：`Users.PasswordHash VARBINARY(512) NULL`（迁移 `20261231131429_AddUserPasswordHash`）；`RegisterRequest`/`LoginRequest` 新增 `Password`；`RegisterAsync` 校验密码（6–64 位）并保存 `PasswordHasher.Hash`；`AuthenticateAsync` 先校验密码（缺失/错误/账号未设密码均 400）再校验账户状态与后台权限；`UserPasswordSeeder` 启动种子为存量无密码账号（含管理员 `13800138000` 与普通存量账号）写入初始密码 `123456`（可由 `Security:DefaultUserPassword` 覆盖）；前端 `LoginView`、`AdminLoginView` 增加「密码」输入框，`RegisterView` 增加「密码」「确认密码」校验并提交 `password`。新增单元测试 4 项（`PasswordHasherTests`）、集成测试 6 项（`AuthServiceIntegrationTests` 3、`AdminLoginIntegrationTests` 1、`UserPasswordSeederTests` 2）。
21. **司机证件新增时选择所属司机（2026-12-31）**：`IDriverManagementService.GetListByUserIdAsync` 与 `GET api/drivers/mine` 返回本人全部司机档案（含已注销，`Id` 倒序最新在前，仅本人）；前端 `DriverCertificatesView` 头部新增「所属司机」下拉（本人全部档案，默认最新未注销档案，全部已注销时选中最新档案只读），切换后按所选 `driverId` 加载证件；新增证件弹窗「所属司机」仅列未注销档案，保存按所选 `driverId` 调用既有创建接口并在成功后切换到该档案；已注销档案隐藏新增/换发/修改/提交审核并展示只读提示；服务端既有校验（非本人档案 404、已注销档案 400）不变。新增集成测试 2 项（`GetListByUserIdAsync_ShouldReturnAllProfilesLatestFirst`、`GetListByUserIdAsync_ShouldReturnOnlyOwnProfiles`）；无数据库结构变更、无新迁移。
22. **后台用户、司机与订单列表（2026-12-31，`admin-data-lists`）**：`IAdminQueryService` / `AdminQueryService`（`Application/Admin`、`Infrastructure/Services/Admin`）与 `AdminController`（`api/admin`）新增三个只读分页列表。用户列表要求 `RBAC_MANAGE`（`ModuleCode=RBAC`、`ResourceType=USER`），关键字匹配用户编号、昵称或完整登录身份值 HMAC 摘要，身份值仅脱敏展示；司机列表要求 `DRIVER_AUDIT`（`DRIVER`/`DRIVER`），返回全部档案含已注销，状态筛选 `driverStatus`/`auditStatus`，按 `Drivers.UpdatedAt` 展示状态更新时间，返回 `rowVersion`；订单列表要求 `DEAL_MANAGE`（`DEAL`/`FREIGHT_DEAL`），以 `FreightDeals` 成交记录为「订单」并关联货源/货主/司机快照。三个接口无权限均写 `ACCESS_DENIED` 失败审计并返回 403，排序字段白名单外或非法分页/枚举返回 400。司机状态变更复用 `PUT api/drivers/{driverId}/platform-status`（正常 ↔ 禁用，已注销 400）。前端新增 `AdminUsersView.vue`（`/admin/users`）、`AdminDriversView.vue`（`/admin/drivers`，禁用/恢复正常带 `rowVersion`）、`AdminDealsView.vue`（`/admin/deals`），`AdminLayout` 菜单与 `AdminIndexView` 入口按权限码显示。新增集成测试 `AdminQueryServiceTests` 9 项（`DealTestHelper.CreateActiveDealAsync` 新增可选 `plateNumber` 以支持同库多成交）。无数据库结构变更、无新迁移。
23. **后台管理员写操作（2026-12-31，`admin-write-operations`，已归档）**：`IAdminUserService` / `AdminUserService`（`Application/Admin`、`Infrastructure/Services/Admin`）与 `AdminController` 新增 `PUT api/admin/users/{userId}/status?targetStatus=&rowVersion=`。支持 `Normal(1)`、`Disabled(2)` 与代用户注销 `Cancelled(3)`；已注销 400、自禁用 400「不能禁用当前登录的账户。」、自注销 400「不能注销当前登录的账户。」、同状态幂等 204、过期 `rowVersion` 409；禁用与注销时撤销该用户全部未撤销会话，代注销保留登录身份绑定且不可逆（原身份再次注册 400）；写 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计（摘要含「后台禁用」「后台注销」「后台恢复…为正常状态」），无权限 403 + `ACCESS_DENIED` 失败审计。`AdminUserListItemDto` 增加 `RowVersion`。前端 `AdminUsersView.vue` 增加禁用/恢复正常/注销操作（自禁用与自注销按钮不可用），`AdminDealsView.vue` 接入取消成交/确认解除/拒绝解除弹窗（原因必填 ≤500、备注可选）并复用既有 `api/deals/**`。新增 `AdminUserServiceTests` 7 项；成交写操作状态流转由既有 DB08 测试覆盖。无数据库结构变更、无新迁移。

24. **后台司机详细操作（2026-12-31，`admin-driver-detail`）**：`IAdminQueryService.GetDriverDetailAsync` / `AdminQueryService` 与 `AdminController` 新增 `GET api/admin/drivers/{driverId}`（`DRIVER_AUDIT`，`DRIVER`/`DRIVER` 失败审计）；返回 `AdminDriverDetailDto`（司机档案字段含 `LastAuditedByUserId` 与 `rowVersion`、所属用户编号/昵称/账户状态/脱敏登录身份、全部证件 `AdminDriverCertificateDto` 按 `DriverId` 过滤且当前版本在前，无证件为空数组）；`driverId <= 0` 400「司机 ID 必须大于 0。」，司机不存在 404「司机档案不存在。」，无权限 403「无权查看后台司机详情。」；证件号码沿用既有口径仅返回 `hasCertificateNumber`，不返回明文、密文或摘要。前端 `AdminDriversView.vue` 操作列新增「详细」按钮（列宽 170），弹窗展示司机信息 `el-descriptions` 与证件信息 `el-table`，无证件时虚线框居中展示「暂时无」；`openDetail` 以自增序号丢弃过期响应并校验 `result.id === row.id`，失败清空并关闭弹窗；`api/index.ts` 新增 `getAdminDriverDetailApi`。新增集成测试 3 项。

25. **货源货物类型、地区选择与自行上架调整（2027-01-01，`freight-publishing-adjust`）**：`Freight.CargoType` 改为 `string?`（`NVARCHAR(50) NULL`，迁移 `20261231170712_ChangeFreightCargoTypeToText`，差异报告第 15 节与 `15_Freights.md`）；`FreightManagementService` 货物类型去除首尾空白、纯空白归一 `NULL`、超过 50 字符 400「货物类型长度不能超过 50 个字符。」，修改货物类型递增 `FreightVersion` 并失效旧报价；`UpdateAsync` 不再重置审核状态；`ChangeStatusAsync` 支持发布人自行上架（`targetStatus=3`：草稿/下架/待审核 → 招募中，暂停 → 恢复不改变审核状态与发布时间；校验有效期未过与指定司机名单非空；首次写 `PublishedAt`、审核状态置通过、写一条 `FreightAuditRecords`：`AuditAction=Approved`、`OperatorType=NormalUser`、`AuditRemark="发布人自行上架。"`）；非发布人（含管理员）上架 404；`IFreightAuditService`/`FreightAuditService`/`FreightAuditController` 仅保留 `GET api/freight-audits/{freightId}/history`（非本人返回空），删除 `submit`/`approve`/`reject`/`pending`；前端新增 `src/cityrelay-web/src/data/regions.ts`（34 省与地级市 6 位代码），`FreightEditView.vue` 货物类型改选填输入、省市编码改可搜索下拉联动（字段名不变、区县仍选填文本），`FreightDetailView.vue` 与 `FreightMineView.vue` 新增「上架」入口并移除「提交审核」，删除 `FreightAuditPanel.vue`、`AdminAuditView` 仅留车辆/司机审核、后台审核入口仅要求 `VEHICLE_AUDIT`/`DRIVER_AUDIT`；`FREIGHT_AUDIT` 权限码与 `FreightStatus.PendingAudit` 保留兼容；新增/调整集成测试；端到端 30/30 项通过。

26. **车辆证件审核链路与后台审核页（2027-01-01，`vehicle-certificate-audit`）**：`VehicleCertificateService` 新增 `SubmitAuditAsync`（本人提交，`RowVersion` 8 字节校验，仅当前版本、车辆正常、未提交/已拒绝可提交，提交后置待审核并清空审核信息）、`ApproveAsync` / `RejectAsync` / `ReviewAsync`（`VEHICLE_AUDIT` 权限，拒绝必须填写审核意见，仅当前版本待审核可审，`RowVersion` 乐观并发，记录审核人/时间/去空白意见）、`GetPendingPageAsync`（待审核分页，仅当前版本待审核，含车辆编号、车牌号、车主用户与 `HasCertificateNumber`），构造注入 `AuditLogWriter`，无权限写 `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` 失败审计；`UpdateAsync` 对已拒绝证件修改后置为未提交并清空 `AuditRemark` / `AuditedByUserId` / `AuditedAt`；新增 `VehicleCertificateController`（`api/vehicle-certificates`：`POST vehicles/{vehicleId}`、`PUT {certificateId}`、`POST {certificateId}/versions`、`POST {certificateId}/audit?rowVersion=`、`GET pending`、`POST {certificateId}/approve`、`POST {certificateId}/reject`、`GET {certificateId}`、`GET vehicles/{vehicleId}`）；`RbacRules` 中 `VEHICLE_AUDIT` 说明扩展为「车辆资料与车辆证件审核」（不新增权限码）；前端 `types/enums.ts` 新增 `VehicleCertificateStatus` 与标签，`types/models.ts` 新增车辆证件 DTO 与待审核分页类型，`api/index.ts` 新增车辆证件管理与审核 API，新增 `views/admin/VehicleCertificateAuditPanel.vue` 并在 `AdminAuditView.vue` 增加「车辆证件审核」标签页（`VEHICLE_AUDIT`）；新增 `VehicleCertificateAuditTests` 集成测试 21 项；无数据库结构变更、无新迁移；端到端 46/46 项通过。

27. **后台司机证件审核模块（2027-01-01，`admin-driver-certificate-audit`）**：`IAdminQueryService.GetDriverCertificatesPageAsync` 与 `GET api/admin/driver-certificates`（`DRIVER_AUDIT` 权限 + `DRIVER`/`ACCESS_DENIED` 失败审计；司机姓名模糊、完整登录身份 HMAC 精确匹配、证件状态与更新时间范围筛选、白名单排序分页，身份仅脱敏展示）；前端 `DriverCertificateAuditPanel.vue` 与后台「司机证件审核」标签页（列表、详情预览与审核记录、通过/拒绝、拒绝必填意见，`rowVersion` 透传）；审核操作复用 `api/driver-certificates` 既有端点；新增集成测试 10 项；无新迁移；端到端 30 项断言通过。

28. **报价资格反馈与司机证件老版本自动作废（2027-01-01，`quotation-guidance-and-cert-auto-void`）**：`DriverQualificationCheckDto` 增 `Guidance`（13 条「未满足原因 + 补充指引」文案映射）、`DriverQualificationDto` 增 `ExpiringCertificates`（30 天内到期非阻断提醒），报价被拒消息聚合全部失败项与指引；`CreateNewVersionAsync` 换发时老版本待审核自动作废（置已拒绝、固定意见「提交新版本，老版本自动作废」、审核人空、与 `IsCurrent=false` 同事务，前端显示「系统自动」），已通过/已过期老版本不变；前端货源详情页资格明细对话框（逐项原因/指引/「前往处理」路由）、提交阻断与后端兜底提示；存量卡单（司机证件 Id 3）一次性收敛；新增集成测试 5 项；无新迁移；端到端 39 项断言通过。

29. **司机档案审核开关（2027-01-01，`driver-audit-auto-approve-toggle`）**：系统配置键 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`，后台既有「系统配置」页管理，`SYSTEM_CONFIG_MANAGE`），**默认关闭（自动审核通过）**（配置缺失/禁用/取值非法或 false 一律自动通过，仅 true 且启用走人工审核）；`SystemConfigurationReader` 实时读取；`DriverAuditService.SubmitAsync` 事务内自动通过（复用 `Approved`、固定意见「无需人工审核，系统自动通过」、审核人空、单条 `Approved` 历史）；新增 `GET api/driver-audits/toggle` 与 `POST api/driver-audits/auto-approve-pending`（`DRIVER_AUDIT`，开关开启 400「人工审核开关开启时不能批量自动通过。」，写 `DRIVER_AUDIT_AUTO_APPROVE` 审计）；前端 `DriverAuditPanel` 提示条与一键按钮（二次确认）；新增集成测试 6 项（既有 6 项人工流程用例显式播种 true 配置适配）；无新迁移、无新权限码；端到端 44 项断言通过。**部署注意：需要人工审核的环境必须显式创建该配置并置 `true`。**

30. **司机证件审核开关（2027-01-01，`driver-certificate-audit-auto-approve-toggle`）**：系统配置键 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`（与档案开关共用 `SystemConfigurationReader`），**默认关闭（自动审核通过）**；`DriverCertificateService.SubmitAuditAsync` 事务内自动通过（固定意见「无需人工审核，系统自动通过」、审核人空、审核时间为提交时间；未提交与被拒重提均适用，自动通过且未过期证件即时满足报价资格证件项），取值 true 时进入待审核；新增 `GET api/driver-certificates/toggle`（含 `pendingCount`）与 `POST api/driver-certificates/auto-approve-pending`（`DRIVER_AUDIT`，仅处理 `IsCurrent=true AND CertificateStatus=Pending`、开关开启 400、写 `DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计）；前端 `DriverCertificateAuditPanel` 提示条与一键按钮、司机端提交后自动通过提示；新增集成测试 7 项（既有 4 项依赖「提交→待审核」用例显式播种 true 适配）；全量集成 378/378、单元 134/134；无新迁移、无新权限码；端到端 51 项断言通过。**部署注意同上。**

31. **车辆资料与车辆证件审核开关（2027-01-01，`vehicle-audit-auto-approve-toggle`）**：系统配置键 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 与 `VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`），**默认关闭（自动审核通过）**；`VehicleAuditService.SubmitAsync` 同事务自动通过（固定意见「无需人工审核，系统自动通过」、审核人空、写单条 Approved 记录）与 `VehicleCertificateService.SubmitAuditAsync` 自动通过（固定意见、审核人空、审核时间非空），取值 true 时进入待审核；新增 `GET api/vehicle-audits/toggle`、`POST api/vehicle-audits/auto-approve-pending`（`VEHICLE_AUDIT`，仅待审核且未注销车辆）、`GET api/vehicle-certificates/toggle`（含当前版本待审核数量）、`POST api/vehicle-certificates/auto-approve-pending`（仅当前版本待审核、开关开启 400、写 `VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计）；后台「审核管理」页新增「审核开关」控制区（`SYSTEM_CONFIG_MANAGE`，集中切换司机/车辆四个开关，写入复用系统配置接口并沿用配置审计）；车辆/车辆证件审核面板提示条与一键按钮、车主端提交后自动通过提示；新增集成测试 13 项（车辆资料 6、车辆证件 7），既有车辆提交待审核用例显式播种 true 适配；无新迁移、无新权限码；全量集成 391/391（24m08s）、单元 134/134、构建 0 错误 0 警告；容器重建并完成端到端验证（75 项断言通过，默认自动通过 → 开启待审核 → 一键互斥 400 → 关闭后一键消化存量 → 被拒重提自动通过 → 审计与权限校验）。**部署注意：需要人工审核的环境必须在上线时显式开启对应开关。**

32. **后台货源列表与文件管理独立页面（2027-01-01，`admin-freight-and-file-pages`）**：后端 `IAdminQueryService.GetFreightsPageAsync` / `AdminQueryService` 与 `AdminController` 新增 `GET api/admin/freights`（`FREIGHT_AUDIT` 权限，`FREIGHT`/`ACCESS_DENIED`/`FREIGHT` 失败审计；关键字匹配货源编号/标题/货物名称/货主昵称、货源状态与审核状态筛选、白名单排序（id/freightNo/freightStatus/auditStatus/freightVersion/publishedAt/createdAt/updatedAt）与分页；列表项不含地址、联系人、电话、密文，返回 `rowVersion` 仅用于状态变更并发控制）；新增 `IAdminFreightService` / `AdminFreightService` 与 `PUT api/admin/freights/{freightId}/status?targetStatus=&rowVersion=`（要求 `FREIGHT_AUDIT` 权限且具备启用 `PLATFORM_ADMIN` 角色，仅支持上架（`targetStatus=3`，含暂停恢复；草稿/待审核/已下架/已暂停 → 招募中，上架置审核通过、首次写 `PublishedAt` 并新增一条 `FreightAuditRecords`（备注「后台管理员上架。」、`OperatorType=PlatformAdmin`），恢复不写历史）与下架（`targetStatus=5`），已过期/已成交拒绝，同状态幂等 204，空 `rowVersion` 400、旧 `rowVersion` 409、不存在 404，成功写 `FREIGHT`/`FREIGHT_STATUS_CHANGE`/`FREIGHT` 审计，权限不足写 `ACCESS_DENIED` 审计并 403「无权变更货源状态。」，参数错误 400）；`GET api/rbac/me/permissions` 新增返回启用角色编码 `roleCodes`；前端 `AdminFreightsView.vue`（`/admin/freights`：筛选、服务端排序分页、省市名称映射、期望价与审核状态展示，末尾固定「操作」列（宽 190）提供「查看」货源详情弹窗（只读 `el-descriptions`，不含地址与联系方式）与按状态展示的「上架」/「恢复上架」/「下架」（`link` + `size="small"`，二次确认、成功提示并刷新）：已过期/已成交显示「不可操作」，非 `PLATFORM_ADMIN` 或缺权限时按钮禁用并 `title` 提示「需要平台管理员角色（PLATFORM_ADMIN）与 FREIGHT_AUDIT 权限」，过期货源禁用上架并提示「货源已过期，不能上架」，失败后刷新列表同步 `rowVersion`）与 `AdminFilesView.vue`（`/admin/files`，复用既有 `GET /api/files`、`GET /api/files/{id}/content`、`DELETE /api/files/{id}`：分类/状态/上传人 ID 筛选、下载、二次确认逻辑删除，已删除只读、存储异常仅可删、无上传入口；说明文案标注删除他人文件需 `PLATFORM_ADMIN` 角色 + `FILE_MANAGE`）；`stores/auth.ts` 新增 `roles`/`hasRole`；`AdminLayout` 菜单与 `AdminIndexView` 入口同步；新增集成测试 4 项；全量集成 398/398（24m09s）、单元 134/134、`dotnet build` 0 错误 0 警告、`vue-tsc` 0 错误、`npm run build` 11.58s、OpenSpec 35/35；容器重建并完成端到端验证（65/65 项）；无新迁移、无新权限码。**取舍**：后台仅支持上架（含恢复）与下架，不支持暂停或置过期；平台审核员可查看不可操作；管理员仍不能调用发布人接口（404）。

**已确认的业务语义（不得再反复询问）：**

- 司机一期必备证件 = 身份证 + 驾驶证；从业资格证非必备（`DriverQualificationRules.RequiredCertificateTypes`）。
- 司机资料修改后强制重置审核状态为未提交（与车辆侧一致）。
- 司机状态变更权限归属：用户侧自助入口**只允许本人注销**；禁用与恢复正常属平台侧动作，由 `ChangeStatusByPlatformAsync`（`PUT api/drivers/{driverId}/platform-status`）提供，要求 `DRIVER_AUDIT` 权限并写 `DRIVER_STATUS_CHANGE` 审计。
- 司机注销后可**重新建立独立新档案**（2026-12-31 确认）：同一用户最多保留一份未注销档案（正常/禁用），已注销历史档案可多条；新档案重新编号、重新提交证件与审核，旧档案保持不变且不继承到新档案；已注销档案不进入待审核列表、不可审核；数据库以过滤唯一索引 `UX_Drivers_UserId_Active (UserId) WHERE DriverStatus<>3` 兜底。
- 司机证件正反面附件为**选填**。
- 货源修改采用**全量替换语义**：请求携带的非敏感字段整体覆盖原值；未携带的可空字段按清空处理并计为字段变化；起点地址、终点地址、装货电话、卸货电话等敏感字段未携带时保留原值。客户端需先读详情再整体提交。
- 报价与成交历史的操作人类型以代码定义为准：**1 司机、2 货主、3 系统、4 平台后台管理员**（2026-12-31 裁定；原基线表设计文档写作「1 货主、2 司机、3 管理员、4 系统」，已修订）。**不要与审核记录表使用的 `AuditOperatorType` 混用**——后者取值为 1 普通用户、2 平台后台管理员、3 系统。
- 成交解除申请（2026-12-31 确认）：**货源发布人或成交司机任一方**均可发起，原因必填。
- 成交解除审核（2026-12-31 确认）：**平台后台管理员**执行，确认解除记 `ActionType=3`、拒绝解除记 `ActionType=4`，原因必填。
- 管理员取消（2026-12-31 确认）：状态 **1 成交有效与 2 解除处理中均可**由平台后台管理员取消，原因必填，记 `ActionType=5`。
- 管理员操作鉴权（2026-12-31 确认，RBAC 阶段已落地）：按权限码判定 —— 车辆审核 `VEHICLE_AUDIT`、司机审核与司机证件审核及司机平台侧状态 `DRIVER_AUDIT`、货源审核 `FREIGHT_AUDIT`（2027-01-01 取消管理员货源审核后该权限码保留但不作为后台入口条件）、成交处置 `DEAL_MANAGE`；无权限写 `ACCESS_DENIED` 失败审计并拒绝。
- `FileCategory` 6—9（2026-12-31 确认）：**维持 1—5 为开放分类，6—9 保留不开放**，上传接口直接拒绝；证件细分由 `CertificateType` 表达。
- `FileStatus = 3`（2026-12-31 确认）：**存储异常**（枚举成员更名 `StorageError`），不提供归档状态。
- 文件访问权限（2026-12-31 确认，RBAC 阶段升级）：**上传者本人，或持有 `FILE_MANAGE` 权限的后台用户**；普通用户列表强制本人范围；删除他人文件需同时满足「启用 `PLATFORM_ADMIN` 角色 且 `FILE_MANAGE` 权限」。
- DB13 交付范围（2026-12-31 确认）：文件管理 + 审计日志 + 系统配置三表整体收口。
- RBAC 权限码粒度（2026-12-31 确认）：**按模块单一权限码，共 8 个**（`VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`SYSTEM_CONFIG_MANAGE`、`AUDIT_LOG_VIEW`、`RBAC_MANAGE`）。
- RBAC 默认角色映射（2026-12-31 确认）：**`PLATFORM_ADMIN` 拥有全部 8 个；`PLATFORM_AUDITOR` 拥有三类审核 + `DEAL_MANAGE` + `AUDIT_LOG_VIEW` + `FILE_MANAGE`，不含 `SYSTEM_CONFIG_MANAGE` 与 `RBAC_MANAGE`**。
- RBAC 初始化方式（2026-12-31 确认）：**应用启动幂等种子（角色/权限/默认映射，已撤销映射不回填）+ 配置项 `Rbac:BootstrapAdminUserIds` 指定首个管理员（写系统审计）**。
- RBAC 交付范围（2026-12-31 确认）：RBAC 管理接口全量（角色/权限/角色权限/用户角色，全部写审计）+ 三类审核与成交处置改权限码判定 + 文件/配置/审计接口升级权限码判定 + 开放司机禁用与恢复正常的平台侧入口。
- 车辆证件审核（2027-01-01 确认，`vehicle-certificate-audit`）：与司机证件审核同构 —— 复用 `VEHICLE_AUDIT` 权限码（不新增权限码）、拒绝必须填写审核意见、被拒绝证件修改后置为未提交并清空审核信息、审核仅保留证件行上最近一条审核信息（不写 `VehicleAuditRecords`）、待审核分页仅含当前版本待审核证件；车主端页面为 `VehicleCertificatesView.vue`（路由 `/vehicles/certificates`、侧边栏「车辆证件」入口，2027-01-01 同日补齐，与司机证件页同构：车辆下拉、新增/修改/换发/提交审核、禁用/注销车辆收敛维护入口），后台审核界面为 `AdminAuditView` 的「车辆证件审核」标签页。

**待项目负责人确认（不得自行拍板）：**

- 货源变更提案 `freight-publishing-and-audit/proposal.md` 第 6 节共 6 项（可见性与司机资格关系、`CargoType`/各单位字段字典、分页上限与默认排序、附件数量与大小上限、是否允许重新上架、全量替换语义是否符合客户端预期）。
- 报价变更提案 `quotation-and-negotiation/proposal.md` 第 6 节剩余 5 项（货主议价是否立即改写金额、司机改价的定价模式限制、拒绝后能否重新报价、议价中能否直接接受、接受推进到已接受还是已成交）。其中 `OperatorType` 语义已于 2026-12-31 裁定，见上方「已确认的业务语义」。
- `FileRecords.FileCategory` 6—9、`FileRecords.FileStatus = 3` 的业务语义已于 2026-12-31 确认（见上）。
- 成交解除或取消后货源是否允许货主重新上架（当前一律保持已成交，`REQ-DEAL-011` 禁止自动重新开放）；成交后是否递增 `FreightVersion`（当前保持不变）。

**尚未实现：** 前端单元测试/E2E 测试与 ESLint、Prettier 工具链；成交解除审核已由订单管理页承载，是否另设独立页面待确认；compose 内置 SQL Server、镜像仓库与 CI 流水线、HTTPS/TLS 终止（前后端本地 Docker 容器化与 Nginx 反向代理已完成）。后端业务服务与 Web API（含后台 RBAC 权限判定与管理接口、当前用户权限码与角色码查询、后台专用登录接口、后台货源列表与后台货源上下架接口）、前端首期与后台管理页面（含后台独立入口、后台货源列表 `/admin/freights`（含操作列与详情弹窗）与文件管理 `/admin/files` 独立页面）均已全部落地。

> 说明：`PlatformRoleCodes`（`PLATFORM_ADMIN` / `PLATFORM_AUDITOR`）、`PlatformPermissionCodes`（8 个权限码）与 `DomainValidationLimits`（最小议价轮次、车辆类型编码上下限）常量类已存在并接入业务代码（`PlatformRoleAuthorization`、`RbacRules`、`RbacSeeder`、`QuotationManagementService`、`VehicleManagementService`）；`RbacRules` 定义默认角色与权限映射；同目录另有 `AuditLogCodes`（审计模块/动作/资源类型编码）、`FileRules`、`SystemConfigurationRules`、`AuditLogRules`。

## 八、接手后的工作顺序

**已完成：报价与议价（DB07，2026-12-31）。** 详见 `changes/quotation-and-negotiation/`。

**已完成：撮合成交记录（DB08，2026-12-31）。** 详见 `changes/deal-record-lifecycle/`（proposal / design / tasks / spec delta，12 条新增需求）。已落地：接受事务补完与快照、解除申请、确认解除、拒绝解除、管理员取消、成交查询与可见性、`FreightDealStatus` 枚举化、`FreightDealActionType` 新建、`FreightDealWriter` 并发安全历史写入。DB08 遗留 4 项见 `tasks.md` 第 8 节（RBAC 校验、`AuditLogs` 写入、货源不再开放、成交后版本不递增）。

**已完成：文件管理与审计（DB13，2026-12-31）。** 详见 `changes/file-config-audit-service/`（proposal / design / tasks / spec delta，9 条新增需求）。已落地：文件上传校验与存储隔离、文件访问授权、逻辑删除与引用检查、存储异常标记；系统配置校验、秘密凭据拦截与 RowVersion 并发；审计写入器、请求上下文、摘要脱敏、只增保护与查询权限；成交创建与四类成交状态变更接入审计。`FileCategory` 6—9 与 `FileStatus = 3` 语义已确认并固化。遗留 5 项见 `tasks.md` 第 8 节（RBAC 权限码、对象存储适配、短期签名地址、物理文件无分布式事务、前端界面）。

**已完成：后台 RBAC 角色权限判定与管理（DB03，2026-12-31）。** 详见 `changes/rbac-permission-enforcement/`（proposal / design / tasks / spec delta，7 条新增需求）。已落地：8 个模块级权限码与默认角色映射、四表权限判定链、启动幂等种子与 `Rbac:BootstrapAdminUserIds` 首个管理员、RBAC 管理接口全量（14 个端点）、三类审核/司机证件审核/成交处置改权限码判定并写 `ACCESS_DENIED` 失败审计、文件/配置/审计接口权限收紧（含文件删除双重条件）、司机平台侧禁用与恢复正常入口。遗留 4 项见 `tasks.md` 第 8 节（前端菜单/按钮权限、无权限缓存、角色与权限不支持删除、报价资源权限）。

**已完成：前端工程首期（2026-12-31）。** 详见 `changes/frontend-web-application/`（proposal / design / tasks / spec delta，8 条新增需求）。已落地：`src/cityrelay-web`（Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite）；`api/http.ts` 统一封装令牌注入、401 单飞刷新与请求重放、统一错误提示、`silent` 静默请求与携带令牌的 Blob 下载；认证（登录/注册/退出）与路由守卫；`AppLayout` 按业务身份展示菜单；核心业务主流程页面（工作台与报价资格、个人资料与登录身份、司机档案与证件、车辆列表与详情、我的货源、货源发布与修改、货源详情（报价/成交/附件/指定司机/审核历史）、货源浏览与详情（提交报价）、报价详情与议价、成交详情、我的文件）；后台管理占位页；补齐 `DriverAuditController` 的 `submit` 与 `history` 端点。遗留见 `tasks.md` 第 8 节（后台管理页面、按钮级权限控制、单位字典裁定、前端测试与工具链、生产部署方案）。

**已完成：后端本地 Docker 部署（2026-12-31）。** 详见 `changes/local-docker-deployment/`（proposal / design / tasks / spec delta，4 条新增需求）。已落地：`src/CityRelay.WebApi/Dockerfile`（ASP.NET Core 10 运行时、`cityrelay` 非 root、8080）、根目录 `docker-compose.yml`（`cityrelay-api`、`5237:8080`、`env_file: .env`、命名卷 `cityrelay-files`、健康检查）、`.env.example`、`.dockerignore`（白名单 `publish/`）、`Program.cs` 的 `Database:ApplyMigrationsOnStartup`（默认关闭，开启时在 RBAC 种子前执行迁移，失败终止启动）。实测：镜像构建成功、容器健康、迁移与 RBAC 种子应用、`/health` 200、未认证 401、普通用户 403、bootstrap 管理员访问 `/api/rbac/roles` 200。遗留见 `tasks.md` 第 5 节（前端容器化与反向代理、compose 内置 SQL Server、镜像仓库与 CI）。

**已完成：前端容器化与 Nginx 反向代理（2026-12-31）。** 详见 `changes/local-docker-deployment/`（`tasks.md` 第 5 节）。已落地：`src/cityrelay-web/Dockerfile` 与 `nginx/default.conf`、`docker-compose.yml` 新增 `cityrelay-web`（`8080:80`），统一入口 `http://localhost:8080` 托管 `dist/` 并反向代理 `/api/` 与 `/health`。

**已完成：后台管理前端页面与当前用户权限码查询（2026-12-31）。** 详见 `changes/admin-management-frontend/`（proposal / design / tasks / spec delta，6 条新增需求）。已落地：后端 `GET /api/rbac/me/permissions`（仅需已登录且账户正常，返回启用角色关联的启用权限码，不写审计）与 2 项集成测试；前端权限码状态与菜单过滤；后台审核管理（车辆/司机/货源待审核列表、通过/拒绝、拒绝必填意见、司机平台侧禁用与恢复正常）、角色权限（角色、权限、用户角色）、系统配置、审计日志页面；`/admin` 索引按权限跳转；无权限时页面明确提示且不发起请求。已通过容器端到端联调验证。

**已完成：后台独立登录与页面隔离（2026-12-31）。** 详见 `changes/admin-portal-separation/`（proposal / design / tasks / spec delta，3 条新增需求）。已落地：后端 `POST /api/auth/admin/login`（账户正常 + 至少一个经启用角色获得的启用权限，否则 403 且不建会话；身份不存在/账户不可用 400）与 `AdminLoginIntegrationTests` 5 项；前端独立登录页 `/admin/login`（`AdminLoginView`）与独立布局 `AdminLayout`（仅后台菜单，退出回 `/admin/login`）；`/admin/**` 独立路由组与守卫；普通端 `AppLayout` 与 `/login` 不再含后台菜单与路由；`http.ts` 后台路径失效跳 `/admin/login`。已通过容器端到端联调验证（后台登录 200/403/400、后台路由回落 200、普通登录不变）。

**已完成：司机注销后重新建立档案（2026-12-31）。** 详见 `changes/driver-reregistration/`（proposal / design / tasks / spec delta，MODIFIED `REQ-DV-001` + ADDED `REQ-DV-027`）。已落地：`Drivers.UserId` 唯一约束改为过滤唯一索引 `UX_Drivers_UserId_Active WHERE DriverStatus<>3`（迁移 `20261231113100_DriverReregistration`）；注销后可创建独立新档案（新 `DriverNo`、正常/未提交），旧注销档案保留为历史；当前档案与资格判定取最新档案；指定司机货源仅按当前未注销档案判定；本人报价与成交按全部司机档案查询；已注销档案不进入待审核列表且不可审核；前端司机档案页注销态提供「重新建立司机档案」入口，司机证件页注销态提示并禁用维护。已通过容器端到端联调验证。

**已完成：密码登录（2026-12-31）。** 详见 `changes/password-login/`（proposal / design / tasks / spec delta，MODIFIED `REQ-AUTH-004` + ADDED `REQ-AUTH-013`）。已落地：`Users.PasswordHash VARBINARY(512) NULL`（迁移 `20261231131429_AddUserPasswordHash`，经批准差异见差异报告第 14 节）；注册密码 6–64 位、`PasswordHasher`（PBKDF2-HMAC-SHA256）；登录与后台登录密码校验；`UserPasswordSeeder` 为存量无密码账号写入初始密码 `123456`（管理员默认密码 `123456`，可由 `Security:DefaultUserPassword` 覆盖）；前端登录页与注册页增加密码输入。已通过容器端到端验证。

**已完成：司机证件新增时选择所属司机（2026-12-31）。** 详见 `changes/driver-certificate-driver-selection/`（proposal / design / tasks / spec delta，MODIFIED `REQ-DV-004` + ADDED `REQ-DV-028`）。已落地：`GET api/drivers/mine`（本人全部司机档案，含已注销，最新在前）；司机证件页「所属司机」下拉与按所选档案加载证件；新增证件弹窗选择所属司机（仅未注销档案）并按所选档案关联创建，创建后切换到该档案；已注销档案只读；新增集成测试 2 项；无数据库结构变更。已通过容器端到端验证。

**已完成：后台管理员写操作（2026-12-31，`admin-write-operations`，已归档至 `changes/archive/2027-01-01-admin-write-operations/`）。** 后端新增 `PUT /api/admin/users/{userId}/status`（`RBAC_MANAGE`，禁用、恢复正常与代用户注销，`rowVersion` 并发，禁止禁用或注销当前登录账户，已注销不可变更，禁用与注销撤销会话、代注销保留登录身份且不可逆，`USER_STATUS_CHANGE` 审计），用户列表返回 `rowVersion`；前端用户管理页增加禁用/恢复正常/注销，订单管理页接入取消成交/确认解除/拒绝解除；新增集成测试 7 项；无新迁移。已通过容器端到端验证；delta 已并入基线 `specs/account-and-access/spec.md` 与新建 `specs/frontend-admin/spec.md`。

**已完成：后台用户、司机与订单列表（2026-12-31，`admin-data-lists`）。** 详见 `changes/admin-data-lists/`（proposal / design / tasks / spec delta，4 条新增需求）。已落地：后端 `GET /api/admin/users`、`GET /api/admin/drivers`、`GET /api/admin/deals` 三个只读分页列表（关键字/状态筛选/白名单排序，未授权 403 + `ACCESS_DENIED` 失败审计）；司机列表展示当前状态、状态更新时间与 `rowVersion`，状态变更复用 `PUT api/drivers/{driverId}/platform-status`；前端 `/admin/users`、`/admin/drivers`、`/admin/deals` 页面与后台菜单入口；新增集成测试 9 项；无新迁移。已通过容器端到端验证。

**已完成：后台司机详细操作（2026-12-31，`admin-driver-detail`）。** 详见 `changes/admin-driver-detail/`（proposal / design / tasks / spec delta，ADDED `REQ-DV-030`、`REQ-ADMIN-FE-011`）。已落地：后端 `GET /api/admin/drivers/{driverId}`（`DRIVER_AUDIT`）返回司机详情、所属用户脱敏身份与名下全部证件（按 `DriverId` 过滤、当前版本在前，无证件空列表）；前端司机列表操作列新增「详细」按钮，弹窗展示司机信息与证件信息，无证件时明确展示「暂时无」，并校验返回详情与所选司机一致；新增集成测试 3 项；无数据库结构变更。已通过容器端到端验证。

**已完成：货源货物类型、地区选择与自行上架调整（2027-01-01，`freight-publishing-adjust`）。** 详见 `changes/freight-publishing-adjust/`（proposal / design / tasks / spec delta，MODIFIED `REQ-FREIGHT-002/004/011/012/013` + ADDED `REQ-FREIGHT-034/035/036`、`REQ-ADMIN-FE-012`）。已落地：货物类型改为选填文本（`NVARCHAR(50) NULL`，迁移 `20261231170712_ChangeFreightCargoTypeToText`，R3.1 差异报告第 15 节）；省市编码改为下拉选择；取消管理员审核，发布人本人自行上架并写入上架历史；移除提交/通过/拒绝/待审核分页端点与后台货源审核页；前端详情与我的货源新增「上架」入口；全量集成 329/329、单元 134/134、OpenSpec 28/28 通过；已通过容器端到端验证（30/30 项）。

**已完成：车辆证件审核链路与后台审核页（2027-01-01，`vehicle-certificate-audit`）。** 详见 `changes/vehicle-certificate-audit/`（proposal / design / tasks / spec delta，MODIFIED `REQ-DV-009` + ADDED `REQ-DV-031/032`、`REQ-ADMIN-FE-013`，同步 `admin-management-frontend` 的 `REQ-ADMIN-FE-002`）。已落地：`VehicleCertificateService` 提交审核、通过/拒绝与待审核分页（`VEHICLE_AUDIT` 权限、`ACCESS_DENIED` 失败审计、拒绝必填意见、`RowVersion` 并发）；`VehicleCertificateController`（`api/vehicle-certificates` 九个端点）；被拒绝证件修改后清空审核字段；`RbacRules` 中 `VEHICLE_AUDIT` 说明扩展；前端 `VehicleCertificateAuditPanel.vue` 与后台「车辆证件审核」标签页；新增集成测试 21 项；无数据库结构变更、无新迁移；OpenSpec 29/29 通过；已通过容器端到端验证（46/46 项）。

**已完成：后台司机证件审核模块（2027-01-01，`admin-driver-certificate-audit`）。** 详见 `changes/admin-driver-certificate-audit/`（proposal / design / tasks / spec delta，ADDED `REQ-DV-034`、`REQ-ADMIN-FE-014`）。已落地：`GET api/admin/driver-certificates`（`DRIVER_AUDIT` 权限与失败审计，姓名模糊、完整手机号 HMAC 精确匹配、状态/时间范围筛选、排序分页、身份脱敏）；前端 `DriverCertificateAuditPanel.vue` 与后台「司机证件审核」标签页（列表/详情预览与审核记录/通过/拒绝，拒绝必填意见）；审核复用既有端点；新增集成测试 10 项；无新迁移。已通过容器端到端验证（30 项断言通过）。

**已完成：报价资格反馈与司机证件老版本自动作废（2027-01-01，`quotation-guidance-and-cert-auto-void`）。** 详见 `changes/quotation-guidance-and-cert-auto-void/`（proposal / design / tasks / spec delta，ADDED `REQ-QUOTATION-016`、`REQ-DV-035`，MODIFIED `REQ-DV-005`）。已落地：资格检查项 `Guidance` 两级文案与 `ExpiringCertificates` 到期提醒、报价拒绝消息聚合、换发时老版本待审核自动作废（固定意见「提交新版本，老版本自动作废」、审核人空）、前端资格明细对话框与「系统自动」标注；存量卡单（司机证件 Id 3）已收敛；新增集成测试 5 项；无新迁移。已通过容器端到端验证（39 项断言通过）。

**已完成：司机档案审核开关（2027-01-01，`driver-audit-auto-approve-toggle`）。** 详见 `changes/driver-audit-auto-approve-toggle/`（proposal / design / tasks / spec delta，MODIFIED `REQ-DV-003`，ADDED `REQ-INFRA-014`）。已落地：`SystemConfigurationReader` 读取 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`，**默认关闭（自动审核通过）**、固定意见「无需人工审核，系统自动通过」、审核人空；`GET api/driver-audits/toggle` 与 `POST api/driver-audits/auto-approve-pending`（开关开启 400、写审计）；后台面板提示条与一键按钮；新增集成测试 6 项；无新迁移。**部署注意：需要人工审核的环境必须显式创建该配置并置 `true`。** 已通过容器端到端验证（44 项断言通过）。

**已完成：司机证件审核开关（2027-01-01，`driver-certificate-audit-auto-approve-toggle`）。** 详见 `changes/driver-certificate-audit-auto-approve-toggle/`（proposal / design / tasks / spec delta，ADDED `REQ-DV-037`、`REQ-INFRA-020`）。已落地：`DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`，**默认关闭（自动审核通过）**、固定意见「无需人工审核，系统自动通过」、审核人空；`GET api/driver-certificates/toggle`（含当前待审核数量）与 `POST api/driver-certificates/auto-approve-pending`（仅处理当前版本待审核、开关开启 400、写审计）；后台面板提示条与一键按钮、司机端提交后自动通过提示；新增集成测试 7 项；无新迁移。**部署注意同上。** 已通过容器端到端验证（51 项断言通过）。

**已完成：车辆资料与车辆证件审核开关（2027-01-01，`vehicle-audit-auto-approve-toggle`）。** 详见 `changes/vehicle-audit-auto-approve-toggle/`（proposal / design / tasks / spec delta，ADDED `REQ-DV-038/039`、`REQ-INFRA-023/024`、`REQ-ADMIN-FE-014`）。已落地：`VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 与 `VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`，**默认关闭（自动审核通过）**、固定意见「无需人工审核，系统自动通过」、审核人空；`GET/POST api/vehicle-audits|vehicle-certificates` 的 toggle 与 auto-approve-pending（开关开启 400、写审计）；后台「审核管理」页内「审核开关」控制区（`SYSTEM_CONFIG_MANAGE`）、车辆/车辆证件审核面板提示条与一键按钮、车主端提交后自动通过提示；新增集成测试 13 项；无新迁移。**部署注意同上。**

**已完成：后台货源列表（含操作列）与文件管理独立页面（2027-01-01，`admin-freight-and-file-pages`）。** 详见 `changes/admin-freight-and-file-pages/`（proposal / design / tasks / spec delta，ADDED `REQ-FREIGHT-037/038`、`REQ-ADMIN-FE-015/016/017`）。已落地：后端 `GET api/admin/freights`（`FREIGHT_AUDIT` 权限 + 失败审计；关键字/货源状态/审核状态筛选、白名单排序分页，敏感字段不外泄，返回 `rowVersion`）与 `PUT api/admin/freights/{freightId}/status`（`FREIGHT_AUDIT` + `PLATFORM_ADMIN` 双重校验，仅支持上架（含暂停恢复）与下架，写 `FREIGHT_STATUS_CHANGE`/`ACCESS_DENIED` 审计，并发冲突 409），`GET api/rbac/me/permissions` 新增 `roleCodes`；前端 `/admin/freights` 货源列表页（末尾固定「操作」列：查看详情弹窗与按状态展示的「上架」/「恢复上架」/「下架」，已过期/已成交显示「不可操作」，非平台管理员或过期货源禁用并提示）与 `/admin/files` 文件管理页（复用既有文件列表/下载/删除接口，分类/状态/上传人 ID 筛选、下载、二次确认逻辑删除；已删除只读、存储异常仅可删、无上传入口）；`AdminLayout` 菜单与 `AdminIndexView` 入口同步；新增集成测试 4 项；无新迁移、无新权限码；全量集成 398/398、单元 134/134、`vue-tsc` 0 错误、`npm run build` 11.58s、OpenSpec 35/35；容器重建并完成端到端验证（65/65 项）。

**下一项工作：前端测试与工具链补齐（单元测试/E2E、ESLint、Prettier），以及 OpenSpec 变更归档（当前 26 个活跃变更，含 2027-01-01 的 `admin-driver-certificate-audit`、`quotation-guidance-and-cert-auto-void`、`driver-audit-auto-approve-toggle`、`driver-certificate-audit-auto-approve-toggle`、`vehicle-audit-auto-approve-toggle`、`admin-freight-and-file-pages`）；成交解除审核已由订单管理页承载，是否另设独立页面对接待确认。**

## 九、必须重点保证的业务规则

- 用户可以同时是货主和司机；货主和司机不是后台 RBAC 角色。
- 司机报价必须检查司机和车辆资格。
- 司机使用他人车辆必须有有效授权；授权时间段半开区间 `[StartAt, EndAt)`，不得重叠。
- 货源版本变化必须处理旧报价（已在货源侧实现失效逻辑，DB07 需与之对齐）。
- 报价状态与 `IsActive` 必须一致；报价历史必须完整；历史序号必须并发安全。
- 报价接受与成交创建必须处于同一事务；同一货源不能重复成交。
- 成交快照不得被后续资料修改覆盖。
- 业务历史不得随意物理删除。
- 司机档案人工审核开关（`DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`）**默认关闭：自动审核通过**（2027-01-01 用户确认，`driver-audit-auto-approve-toggle`）；固定意见「无需人工审核，系统自动通过」、审核人为空；需要人工审核的环境必须在部署时创建该配置并置 `true`。
- 司机证件人工审核开关（`DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`）**默认关闭：自动审核通过**（2027-01-01 用户确认，`driver-certificate-audit-auto-approve-toggle`）；固定意见「无需人工审核，系统自动通过」、审核人为空；需要人工审核的环境必须在部署时创建该配置并置 `true`；开关关闭时一键自动通过仅处理当前版本待审核证件（历史版本与其他状态不改写）。
- 车辆资料/车辆证件人工审核开关（`VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED`、`VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`）**默认关闭：自动审核通过**（2027-01-01 用户确认，`vehicle-audit-auto-approve-toggle`）；固定意见与审核人空规则同上；车辆资料一键仅处理未注销待审核车辆、车辆证件一键仅处理当前版本待审核证件（历史版本与其他状态不改写）；开关控制区位于后台「审核管理」页内（需 `SYSTEM_CONFIG_MANAGE`）。
- 四类审核开关均由 `SystemConfigurationReader` 实时读库（无缓存）：仅配置存在、`IsEnabled=true` 且 `ConfigValue` 为 `true`/`1`（大小写不敏感）时启用人工审核，其余情形一律自动审核通过；一键自动通过仅处理各自允许范围的待审核记录，历史版本与其他状态不改写。
- 司机审核历史不记录独立「Submitted」动作用于自动通过场景（状态从未经过待审核），以单条 `Approved` 记录呈现。
- 报价资格未满足时，错误消息与资格接口必须返回「未满足原因 + 补充指引」两级文案（2027-01-01 确认，`quotation-guidance-and-cert-auto-void`），前端明细对话框与后端拒绝消息文案一致。
- 司机证件换发时，待审核老版本自动作废：置已拒绝、固定意见「提交新版本，老版本自动作废」、审核人为空（前端显示「系统自动」）；已通过/已过期老版本不作废（2027-01-01 确认，同变更）。

## 十、开发过程中的处理原则

1. 已经明确的方案不要反复询问；普通技术细节优先采用项目既定推荐方案。
2. 不得为了代码方便改变数据库设计；不得擅自扩大一期范围。
3. 发现设计问题时先报告；重大业务取舍必须等待确认（尤其是第七节列出的待确认项）。
4. 修改行为时同步补充自动化测试；**未实际运行并检查结果，不得声称构建、测试、Migration 或 OpenSpec 校验成功**。
5. 每个阶段输出可核对的文件与测试结果，不得伪造任何验证结论。

### 10.1 已踩过的工程坑（接手前务必阅读）

以下各点是本项目已实证的坑，重构或新建类似逻辑时直接沿用结论，不要重新踩：

1. **`FreightVersion` 无法通过 EF 变更跟踪修改。** 它属于唯一键 `UQ_Freights_DealMatch` 且被成交复合外键 `FK_FreightDeals_FreightPublisherVersion` 引用，EF Core 会抛 `The property 'Freight.FreightVersion' is part of a key and so cannot be modified`。解法：用带并发谓词的 `ExecuteUpdateAsync` 递增版本，陈旧版本影响 0 行时抛 `DbUpdateConcurrencyException`。同理，`EntityEntry.ReloadAsync` 也会触发键保护（回填唯一键属性），必须改为 `Entry(freight).State = EntityState.Detached` 后手工赋值。
2. **`ExecuteUpdate` 的并发谓词必须用 `SaveChanges` 之后刷新过的 `RowVersion`**，用客户端传入的旧令牌永远匹配不到行。
3. **枚举请求未显式赋值时取值为 0**，落在基线 `CHECK` 约束（仅接受 1—N）之外，会在 `SaveChanges` 时抛 CHECK 冲突。服务层必须在写库前用 `Enum.IsDefined` 校验并给出可读错误信息。
4. **DI 注册必须依赖接口而非具体类。** `FreightBrowseService` 曾直接依赖 `FreightManagementService` 具体类，而容器只注册接口，`ValidateOnBuild` 失败导致 WebApi JWT 管道用例全部失败。共享映射逻辑抽到独立映射器（如 `FreightDtoMapper`），服务之间不直接依赖。
5. **`OperatorType` 的 1—4 语义已于 2026-12-31 裁定，按代码侧执行。** 取值为 **1 司机、2 货主、3 系统、4 平台后台管理员**（`Domain/Enums/OperatorType.cs`）。原基线表设计文档（`DB07/20_QuotationRecords.md`、`DB08/22_FreightDealRecords.md`）写作「1 货主、2 司机、3 管理员、4 系统」，1 与 2 的主体正好互换，两份文档已修订；两端均只受 `CHECK (OperatorType IN (1,2,3,4))` 约束，因此结构比对查不出此类语义差异，**同类问题只能靠人工核对文档与枚举定义**。已写入的 `OperatorType.System`（=3）历史记录按裁定后语义正确，无需修数据。**不要与审核记录表使用的 `AuditOperatorType` 混用**——后者取值为 1 普通用户、2 平台后台管理员、3 系统，与本枚举不是同一个语义空间。

6. **接受报价、提交报价与成交状态变更的加锁顺序必须统一为「货源行 → 报价行 → 成交行」。** 接受报价先锁货源行再锁报价行（避免与货源修改路径交叉死锁），提交报价也必须先锁货源行再插入（否则接受事务失效其他报价期间会并发插入新的有效报价）。成交侧的状态变更以成交行 `UPDLOCK, ROWLOCK` 串行化，历史序号在锁内取最大序号加一。任何新增路径若绕开该顺序或使用无锁 `MAX+1`，都会重新引入并发缺陷。

7. **配置了数据库默认值的布尔/枚举列不能依赖 CLR 默认值语义。** 例如 `Role.IsEnabled` 配置了 `HasDefaultValue(BackendRoleStatus.Enabled)`，当 CLR 默认值为 0（`Disabled`）时 EF 会视作「未设置」而落库为数据库默认值 1（`Enabled`）。集成测试中要把角色置为禁用，必须**先以启用状态插入，再单独赋值为禁用并二次 `SaveChangesAsync`**（见 `FileTestHelper.AssignRoleAsync`）；服务端逻辑也应显式赋值，不要依赖 CLR 默认值。

8. **集成测试共享同一测试库，唯一索引会导致用例互相污染。** 例如 `UX_Vehicles_Plate_Active` 过滤唯一索引使同一测试库内多次创建有效车辆不能复用同一车牌（`QuotationTestHelper.CreateVehicleAsync` 固定车牌 `沪A12345`），涉及重复建成交的用例应拆分为独立用例或使用不同车牌。同理，`DealTestHelper.CreateActiveDealAsync` 现在会写入一条 `DEAL_CREATE` 审计，统计审计条数时须显式排除。

9. **RBAC 失败审计口径分两类，不要混为一谈。** 业务模块（车辆/司机/货源审核、司机证件、司机平台侧状态、成交处置等）权限不足时写 `ActionCode = ACCESS_DENIED`；`RbacService` 管理接口权限不足时写 `ActionCode = 本次目标动作编码`（如 `RBAC_QUERY`、`ROLE_CREATE`、`USER_ROLE_ASSIGN`），`ModuleCode` 均为 `RBAC`，且写入失败审计后抛 `UnauthorizedAccessException`。账户不存在/不可用由 `EnsureActiveOperatorAsync` 直接抛异常，不写审计。测试断言审计条数时须按 `ActionResult` / `ActionCode` 过滤，避免把种子（不写审计）与 `CreateActiveDealAsync` 写入的 `DEAL_CREATE` 计入。

10. **RBAC 权限判定没有缓存且依赖数据库实时状态。** `PlatformRoleAuthorization` 为 `internal static`，测试通过各业务服务验证判定结果；测试中禁用角色/撤销权限/禁用权限建议用 `ExecuteDeleteAsync`/`ExecuteUpdateAsync` 直接改库后再 `ChangeTracker.Clear()`（避免旧跟踪实体干扰），并注意 `Role.IsEnabled` 的默认值语义（见第 7 条）。`RbacTestHelper.CreateAdminAsync` / `CreateAuditorAsync` 会先执行种子（默认 2 角色 + 8 权限 + 14 条映射），断言角色总数时不要漏算内置角色。

11. **Docker 镜像采用「宿主机发布 + 运行时镜像」而非多阶段 SDK 构建。** 本机经 Docker Desktop 代理拉取 MCR 带宽受限（`mcr.microsoft.com/dotnet/sdk:10.0` 约 800MB，单层实测约 25KB/s，预计数小时），因此 `Dockerfile` 只基于 `mcr.microsoft.com/dotnet/aspnet:10.0`，由宿主机 `dotnet publish -c Release -o publish` 生成发布产物后 `COPY publish/`。`.dockerignore` 采用白名单（`*` + `!publish/`）；`publish/` 与 `.env` 均被 `.gitignore` 忽略。`docker compose` 子命令在本机不可用（Docker CLI 未启用 compose 插件），须使用独立命令 `docker-compose`（v5.8.1）。

12. **容器内 `UseHttpsRedirection` 仅产生告警，不阻断 HTTP 访问。** 镜像只监听 `http://+:8080`，启动日志会出现 `Failed to determine the https port for redirect.`，属预期；`Production` 环境下 JWT Bearer 使用静态 `TokenValidationParameters`，不触发 HTTPS 元数据拉取。容器连接宿主机 SQL Server 需通过 `extra_hosts: host.docker.internal:host-gateway` 与 `Server=host.docker.internal,1433`。

13. **前端镜像同样采用「宿主机构建 + 运行时镜像」，Nginx 代理有三个易错点。** 前端镜像基于 `nginx:1.27-alpine`，只复制 `dist/` 与 `nginx/default.conf`（`src/cityrelay-web/.dockerignore` 白名单 `*` + `!dist/` + `!nginx/`），不在镜像内运行 Node 构建。`client_max_body_size` 必须不小于后端单文件上限（`FileStorage:MaxFileSizeBytes` 默认 10 MiB），当前设 `12m` 预留 multipart 开销；偏小会在 Nginx 层返回 413 而到不了后端。反向代理使用 Docker 内置 DNS（`resolver 127.0.0.11 valid=10s ipv6=off`）加变量 `$cityrelay_api`，否则后端容器重建更换 IP 后会持续 502 或 Nginx 启动失败。基础安全响应头写在 `server` 块，子 location 用 `expires` 而不是 `add_header` 设置缓存，避免 `add_header` 阻断继承。

14. **司机档案自 2026-12-31 起不再「按用户唯一」。** `Drivers.UserId` 只对未注销档案（`DriverStatus <> 3`）建立过滤唯一索引 `UX_Drivers_UserId_Active`，同一用户可同时存在多条已注销历史档案 + 最多一条未注销档案。**任何按用户查询司机档案的代码不得再使用 `SingleOrDefaultAsync(x => x.UserId == userId)`**（会因多条抛 `InvalidOperationException`）：当前档案用 `OrderByDescending(x => x.Id).FirstOrDefaultAsync`（`DriverManagementService.GetByUserIdAsync`、`DriverQualificationService`）；「当前有效司机身份」用 `DriverStatus != Cancelled` 的最新档案（`FreightBrowseService` 指定司机可见判定）；需要保留历史归属时用该用户全部司机档案 ID 集合（`QuotationManagementService.GetByFreightAsync`、`FreightDealService.GetByFreightAsync`）。`User.Driver` 一对一导航已移除（改为一对多 `WithMany()`）。已注销档案不可修改、不可再次变更状态、不可提交或接受审核。司机证件页需要列出本人全部档案时使用 `GetListByUserIdAsync` / `GET api/drivers/mine`，不要用 `GetByUserIdAsync`（只返回最新一份）。
15. **密码登录上线后，旧调用方必须携带 `password`。** `LoginRequest`/`RegisterRequest` 的 `Password` 为必填位置参数（`new LoginRequest(provider, scope, identity, password)`）；登录接口对缺失密码返回 400「请输入登录密码。」、密码错误或账号未设置密码返回 400「登录账号或密码错误。」、身份不存在仍返回「登录身份不存在或凭证无效。」。`Users.PasswordHash` 为空不代表可跳过校验（一律拒绝），存量账号的初始密码由 `UserPasswordSeeder` 在启动时补齐（仅 `PasswordHash IS NULL`，已有密码不覆盖）；测试里若直接构造 `User` 后走登录，必须为其写入 `PasswordHasher.Hash(...)` 或先执行种子。

16. **`AuditLogWriter` 只有 `Add` 与 `WriteAsync`，没有 `Enqueue`。** `Add()` 随业务变更同事务提交，成功路径必须用 `Add`；`WriteAsync()` 仅用于无挂起变更的失败审计路径。误用不存在的方法会在构建期报错。
17. **MSTest 无 `Assert.Contains`。** 字符串包含断言须使用 `StringAssert.Contains(actual, expected)`；`Assert.Contains` 属于 xUnit，不要混用。
18. **默认行为反转时必须同步适配既有测试。** 例如司机档案/证件审核开关改为默认关闭（自动通过）后，所有依赖「提交→待审核」语义的既有用例须在构造服务前显式播种开关配置 `true`（参考 `SeedManualAuditAsync`），否则提交后直接通过导致后续审核断言失败。此外 `UX_Drivers_UserId_Active` 下同一测试库需造多条活跃司机档案时，必须挂在不同用户下，避免唯一索引冲突。
19. **后端镜像发布命令须指向 WebApi 项目而非整个解决方案。** `dotnet publish CityRelay.sln` 不会更新 `publish/` 下的 API 发布产物；变更后端代码后须执行 `dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 再构建镜像，否则 API 镜像仍运行旧代码（易误判为代码未生效）。
20. **`sqlcmd` 执行含中文 `N'...'` 字面量的数据收敛脚本前须 `SET QUOTED_IDENTIFIER ON;`。** 否则在 sqlcmd/ODBC 默认设置下可能执行失败或语义异常（与建库脚本 DDL-001 同类问题）。

## 十一、验证环境备注

- .NET SDK 10.0.400；OpenSpec CLI 2.2.0（校验命令在 `docs/openspec` 目录执行）。
- 本地 SQL Server 2025（localhost,1433）；连接凭据不写入任何文档或仓库文件，通过环境变量或本机配置提供。
- **集成测试必须显式传 `--settings src/CityRelay.IntegrationTests/.runsettings`**，该文件注入 `CITYRELAY_TEST_SQLSERVER` 与 `CITYRELAY_ALLOW_TEST_DATABASE_CREATION=1`；文件含本地 SQL 账号凭据且已被 `.gitignore` 忽略，**不可提交、不可直接回显**。不传 `--settings` 时单元测试中的 19 项车辆用例会按 Inconclusive 跳过。
- **Windows 集成身份限制**：本机 Windows 集成身份为 `Guest`，`Trusted_Connection=True` 与 `sqlcmd -E` 均无法登录；sqlcmd 需使用连接串中的 SQL 账号，且 SQL 脚本路径含中文时须先复制为 ASCII 路径并用 `cygpath -w` 转换。脚本内使用 `:setvar` 变量时须写成 `$(BaseDb)` 形式（`:` 前缀是 sqlcmd 命令前缀，会被 shell 误解析）。
- 验证库：`CityRelay_R31_Verify`（R3.1 基线，保留）、`CityRelay_EfModel`（模型比对用）、`CityRelay_Migration_Verify`（迁移验证用）；后两者可随时按需重建。
- 基线比对流程：重建 `CityRelay_EfModel` 与 `CityRelay_Migration_Verify` → 两者各跑 `02_建库后结构核验.sql` → 跑 `03_EF模型与基线结构比对.sql` 归零差异。

## 十二、当前实测基线（2027-01-01 货源列表操作列完成后复验）

| 项目 | 结果 |
| --- | --- |
| `dotnet build CityRelay.sln --no-incremental` | 0 错误 0 警告（2027-01-01 货源列表操作列阶段以 `dotnet build CityRelay.sln` 复跑；更早后台货源列表与文件管理页面阶段以 `dotnet build CityRelay.sln` 复跑；更早车辆证件审核阶段 `--no-incremental` 复跑 46.89s） |
| `CityRelay.UnitTests` | 134 / 134 通过，0 失败 0 跳过（须传 `--settings src/CityRelay.IntegrationTests/.runsettings`；含 `RbacRulesTests` 6 项、`PasswordHasherTests` 4 项；2027-01-01 货源列表操作列阶段复跑通过） |
| `CityRelay.IntegrationTests` | **398 / 398 通过，0 失败 0 跳过**（2027-01-01 货源列表操作列阶段全量复跑，24m09s；较上轮 394 新增 4 项：`AdminFreightServiceTests` 上架/恢复上架/下架与历史审计、审核员与普通用户 403 并写失败审计、非法状态与缺失数据校验、参数与并发冲突校验，并补充 `AdminQueryServiceTests` 列表 `rowVersion` 与 `RbacServiceTests` `roleCodes` 断言，定向 30/30 通过）；此前 **394 / 394 通过，0 失败 0 跳过**（2027-01-01 后台货源列表与文件管理页面阶段全量复跑，23m21s；较上轮 391 新增 3 项：`AdminQueryServiceTests` 货源列表字段与筛选排序分页、审核员允许与普通用户拒绝并写失败审计、非法参数校验，后台查询定向 15/15 通过）；此前 **391 / 391 通过，0 失败 0 跳过**（2027-01-01 车辆审核开关阶段全量复跑，24m08s；较上轮 378 新增 13 项：车辆资料 6、车辆证件 7，定向 42/42 通过——车辆审核 14 + 车辆证件审核 21 + 车辆证件开关 7）；含 RBAC、后台专用登录 6 项、后台查询 22 项（12+10） |
| 前端 `npx vue-tsc --noEmit -p tsconfig.json`（`src/cityrelay-web`） | 0 错误（2027-01-01 货源列表操作列阶段复验） |
| 前端 `npm run build`（`src/cityrelay-web`） | 成功（类型检查 + Vite 构建，产物 `dist/`，含后台审核管理页「审核开关」控制区、车辆/车辆证件审核面板开关提示条与一键自动通过按钮、车主端车辆资料与证件提交自动通过提示、后台司机证件审核面板开关提示条与一键自动通过按钮、司机端证件提交自动通过提示、后台货源管理 `/admin/freights`（含操作列与货源详情弹窗）与文件管理 `/admin/files` 独立页面；2027-01-01 货源列表操作列阶段复跑，11.58s，产物 `AdminFreightsView-lWTj-fhm.js` 12.90 kB） |
| 前端开发代理冒烟（后端 http 5237 + Vite 5173） | 首页 200；`/health` 经代理返回 `Healthy`；未认证接口 401；空登录请求 400 |
| 后端 Docker 镜像与容器（`cityrelay-api`，5237→8080，Production）与前端容器（`cityrelay-web`，8080→80） | 货源列表操作列阶段重新发布并重建镜像成功（`dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 与 `npm run build` 后 `docker-compose build`、`docker-compose up -d`，两容器均 `healthy`）；启动日志「No migrations were applied. The database is already up to date.」（既有四条迁移已应用，本轮无结构变更）；`GET /health` 200、未认证 `GET /api/admin/freights` 与 `PUT /api/admin/freights/{id}/status` 401；管理员 `me/permissions` 返回 8 个权限码 + `roleCodes=["PLATFORM_ADMIN"]`；管理员上架/下架/重新上架/同状态幂等 204、非法参数 400、旧 `rowVersion` 409、不存在 404、普通用户 403 且写失败审计、临时审核员（`roleCodes=["PLATFORM_AUDITOR"]`）列表 200 但状态变更 403、管理员调发布人接口仍 404；成功与失败审计核对通过；端到端 65/65 项断言通过；本地库留存测试账号 `13987997881`（货主）/`13987997882`（普通用户）/`13987997883`（临时分配 `PLATFORM_AUDITOR`）、货源「后台操作列E2E货源」（已上架、2 条上架历史）及对应审计记录 |
| 前端 Docker 镜像与容器（`cityrelay-web`，8080→80，统一入口 `http://localhost:8080`） | 司机证件审核开关阶段镜像 `cityrelay-web:local` 重建成功（`nginx:1.27-alpine`，仅 `dist/` 与 `nginx/default.conf`）；容器 `healthy`；`/` 200、`/admin/audits` 200、产物含「车辆证件审核」「司机证件审核」「无需人工审核」「一键自动通过」「已提交，证件已自动审核通过」与 `vehicle-certificates/pending`；`/login`、`/vehicles/1` 回落 200；`/assets/*` 200（`Cache-Control: max-age=604800`、gzip、安全头）；`/health` 经代理 200；未认证 401；经代理注册登录 200、携带令牌 `/api/vehicles` 200、普通用户 `/api/rbac/roles` 403；经代理 multipart 上传 PNG 200 且下载一致；13 MB 上传 413 |
| 后台管理联调（统一入口，2026-12-31） | 管理员（`13800138000`）`/api/rbac/me/permissions` 返回 8 个权限码；`/api/rbac/roles`、`/api/rbac/permissions`、三类 `/pending`、`/api/system-configs`、`/api/audit-logs`、`/api/rbac/roles/1/permissions`、`/api/rbac/users/5/roles` 均 200；普通用户（`13800138001`，userId=6）权限码为空且 `/api/rbac/roles`、`/api/audit-logs`、`/api/vehicle-audits/pending` 403；未认证 `/api/rbac/me/permissions` 401；`/admin`、`/admin/audits`、`/admin/rbac`、`/admin/configs`、`/admin/audit-logs` 回落 200 |
| 后台独立登录联调（统一入口，2026-12-31） | `POST /api/auth/admin/login`：管理员（`13800138000`，userId=5）200、普通用户（`13800138001`）403（「当前账号不具备后台管理权限，无法登录后台。」）、未知身份 400；管理员令牌 `GET /api/rbac/me/permissions` 200（8 个权限码）、`GET /api/rbac/roles` 200；`POST /api/auth/login` 对普通用户与管理员均 200；`/admin`、`/admin/login`、`/admin/audits`、`/admin/rbac`、`/admin/configs`、`/admin/audit-logs` 回落 200；入口 JS 含 `/api/auth/admin/login` 与后台登录路由 |
| 司机注销后重新建立档案端到端（统一入口，2026-12-31） | 新用户 `13987543233`（userId=7）：`POST /api/drivers` 200（driverId=2，`D20261231115306F8354DB686`）→ 注销 204 → `current` 状态 3 → 资格不通过（失败项含「司机状态正常」）→ 再次 `POST /api/drivers` 200（driverId=3，新 DriverNo，状态 1、审核 1）→ 资格失败项不含「司机状态正常」→ 未注销时重复建立 400「该用户已存在司机主资料，不能重复建立。」→ 旧档案 `GET /api/drivers/2` 200 且仍为已注销状态；`current` 返回新档案 |
| 密码登录端到端（统一入口，2026-12-31） | 登录缺 `password` 400（模型校验必填）；管理员 `13800138000` 错密码 400「登录账号或密码错误。」；`13800138000` + `123456` 经 `/api/auth/login` 与 `/api/auth/admin/login` 均 200（userId=5，8 个权限码）；存量普通用户 `13800138001` + `123456` 普通登录 200（userId=6）、后台登录 403；注册新用户 `13901835775`（userId=8，密码 `Passw0rd!`）200、正确密码登录 200、错密码 400；短密码注册 400「密码长度需为 6 至 64 个字符。」；存量司机用户 `13987543233` + `123456` 登录 200 |
| 司机证件选择所属司机端到端（统一入口，2026-12-31） | `13987543233`（userId=7）+ `123456` 登录 200；`GET /api/drivers/mine` 200 返回 2 份档案（最新在前：id=3 正常、id=2 已注销）；按所选档案 `GET /api/driver-certificates/drivers/3` 200；已注销档案 `GET /api/driver-certificates/drivers/2` 200 只读；为已注销档案新增证件 400「已注销司机档案不能新增证件。」；按所选正常档案新增证件 `POST /api/driver-certificates/drivers/3` 200（证件 id=1，`GET /api/driver-certificates/1` 返回 `driverId=3`、当前版本、证件号已设置），该档案证件列表可见、已注销档案列表不含；`13800138001`（userId=6）`GET /api/drivers/mine` 200 `[]`，查询他人档案证件与为他人档案新增证件均 404 |
| 后台用户/司机/订单列表端到端（统一入口，2026-12-31） | 管理员（`13800138000`）后台登录 200；未认证 `/api/admin/users` 401；普通用户（`13800138001`）访问 `/api/admin/users`、`/api/admin/drivers`、`/api/admin/deals` 均 403（「无权查询后台用户列表。」「无权查询后台司机列表。」「无权查询后台订单列表。」）；管理员 `GET /api/admin/users` 200（total=8，身份脱敏如 `139****5775`、`138****8000`），按完整手机号 `keyword=13987543233` 返回 1 条（userId=7）、按昵称排序 200；`GET /api/admin/drivers` 200（total=4，含已注销 2 条）；`driverStatus=3` 筛选 total=2；`keyword=司机乙` total=1；`sortBy=updatedAt&sortOrder=desc` 排序生效；`PUT /api/drivers/3/platform-status?targetStatus=2` 204 → `driverStatus=2` 筛选命中 1 条且 `updatedAt` 刷新 → `targetStatus=1` 204 恢复正常；`GET /api/admin/deals` 200（本地库无成交记录，total=0）；`sortBy=unknown` 400「不支持的排序字段。」 |
| 后台管理员写操作与代注销端到端（统一入口 http://localhost:8080，2026-12-31） | 重新发布并重建后 `cityrelay-api`、`cityrelay-web` 均 `healthy`；管理员后台登录 200、普通用户 `13800138001` 登录 200；禁用/恢复闭环（既有验证）：禁用 204 → 既有令牌 `/api/users/me` 401「账户已被禁用或注销。」、重新登录 400「当前账户已被禁用或注销，无法登录。」→ 恢复 204 后重新登录 200；自禁用 400「不能禁用当前登录的账户。」、空 `rowVersion` 400、过期 `rowVersion` 409、普通用户 403「无权变更用户账户状态。」；订单写接口未认证 401、普通用户 403「无权执行成交管理操作。」、空原因 400「取消成交必须填写原因。」、不存在成交 404「成交记录不存在。」；代注销闭环（本次实测，一次性用户 `13998732721`，userId=10）：普通用户调用代注销 403「无权变更用户账户状态。」、管理员自注销 400「不能注销当前登录的账户。」、空 `rowVersion` 400、代注销 204 → 既有令牌 401「账户已被禁用或注销。」、刷新令牌 401「刷新令牌已失效或已被轮换，禁止重放。」、重新登录 400「当前账户已被禁用或注销，无法登录。」、列表状态 3 且脱敏身份 `139****2721` 保留、`rowVersion` 变化、已注销恢复/再注销均 400「已注销用户不能变更状态。」、原身份重新注册 400「该登录身份已存在，不能重复注册。」、审计 `USER_STATUS_CHANGE` 1 条含「后台注销用户账户」摘要且越权尝试写 `ACCESS_DENIED` 1 条。成交状态流转由既有集成测试覆盖 |
| 后台司机详情端到端（统一入口 `http://localhost:8080`，2026-12-31） | 重新发布并重建后 `cityrelay-api`、`cityrelay-web` 均 `healthy`；注册一次性司机用户并建立档案（driverId=5 关联驾驶证、driverId=6 无证件）：未认证 401；普通用户 403「无权查看后台司机详情。」；管理员查看 driverId=5 200（`certificates` 1 条：类型 2 驾驶证、`hasCertificateNumber=true`、签发 2024-03-01、到期 2030-03-01、当前版本、状态 1；脱敏身份 `137****6111`；响应不含手机号与证件号码明文）；driverId=6 返回 `certificates=[]`；不存在司机 404「司机档案不存在。」；非法 ID 0 → 400「司机 ID 必须大于 0。」；列表关键字与详情归属一致 |
| 车辆证件审核端到端（统一入口 `http://localhost:8080`，2027-01-01，46/46 项通过） | 管理员 `13800138000` 后台登录；注册 E2E 车主与他人；创建正常车辆并新增行驶证（默认未提交、当前版本、证件号已设置）；未提交状态审核 400「证件当前不在待审核状态」、非本人查询/提交 404「车辆证件不存在或无权操作」；车主提交审核 204 → 待审核；管理员 `GET /api/vehicle-certificates/pending` 200 含该项且字段齐全；车主调 pending 403「无权执行车辆证件审核操作」、他人调 approve/reject 403；管理员拒绝无意见 400「审核拒绝必须填写审核意见」且保持待审核；带空白包裹意见拒绝 204 → 已拒绝并记录审核人/时间/去空白意见；车主修改被拒绝证件 204 → 未提交且审核意见/审核人/审核时间全部清空；重新提交后旧 `rowVersion` 审核 409、新 `rowVersion` 通过 204 → 已通过；已通过再提交/再审核 400；换发新版本后旧版本保持已通过且 `isCurrent=false`，历史版本提交与审核均 400，新版本提交并通过 204；不存在证件审核 404「车辆证件不存在」；待审核分页 `pageNumber=0`、`pageSize=101` 均 400；禁用车辆后证件提交审核 400「车辆当前状态不允许提交证件审核」、禁用车辆新增证件 400「只有正常状态的车辆才能新增证件」 |
| 车辆审核开关阶段验证（2027-01-01） | `dotnet build CityRelay.sln` 0 错误 0 警告；单元测试 134/134 通过；车辆相关定向集成测试 42/42 通过（`VehicleAuditServiceTests` 14、`VehicleCertificateAuditTests` 21、`VehicleCertificateAutoApproveToggleTests` 7）；前端 `vue-tsc` 0 错误、`npm run build` 11.91s；`openspec validate --all --strict` 34/34；全量集成 391/391 通过（24m08s）；容器重建后 `cityrelay-api`、`cityrelay-web` 均 healthy；真实容器端到端 75 项断言通过（默认自动通过 → 开启进入待审核 → 开关开启一键 400 → 人工通过/拒绝与被拒修改重提 → 关闭后一键消化存量车辆 1/证件 3 且再次一键为 0 → 被拒重提自动通过 → 审计 `VEHICLE_AUDIT_AUTO_APPROVE`/`VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE`/`ACCESS_DENIED` → 普通用户 403、未认证 401 → 前端构建产物含审核开关控制区与提示条文案；收尾配置置 `false`） |
| 报价资格反馈与换发自动作废端到端（后端直连 `http://localhost:5237`，2027-01-01，39 项断言通过） | 管理员后台登录；注册司机建档后资格判定：未审核与无证件检查项均返回 `guidance`（指引含「司机证件」「提交审核」）、`expiringCertificates` 为空；身份证（20 天后到期）登记提交待审核 → 换发 → 老版本自动置已拒绝(4)、`isCurrent=false`、固定意见「提交新版本，老版本自动作废」、审核人为空，新版本当前且未提交(1)；管理员审核通过新版本 204；资格判定 `expiringCertificates` 恰 1 条（含「到期」「换发」）且因缺驾驶证仍不满足；后台待审核列表不含作废历史版本、已拒绝列表含该记录（固定意见、审核人空） |
| 司机档案审核开关端到端（后端直连 `http://localhost:5237`，2027-01-01，44 项断言通过） | 管理员后台登录；默认状态（无配置）`GET api/driver-audits/toggle=false`；新司机建档提交后直接审核通过（状态 3、固定意见「无需人工审核，系统自动通过」、审核人空、历史单条 Approved 记录）；开关关闭时一键自动通过允许执行；创建配置 true 后 toggle=true、新提交进入待审核(2)、一键 400（「人工审核开关开启时不能批量自动通过」）、人工审核通过 204；配置禁用后 toggle=false 且提交再次自动通过；普通用户查开关 403；关闭状态一键消化存量返回数量；库内留下配置行 Id 1（IsEnabled=false，环境保持默认自动通过） |
| 司机证件审核开关端到端（后端直连 `http://localhost:5237`，2027-01-01，51 项断言通过） | 管理员后台登录；默认（无配置）`toggle={manualAuditEnabled:false,pendingCount:0}`；普通用户查询开关与一键均 403；默认关闭时新提交身份证直接已通过（状态 3、固定意见「无需人工审核，系统自动通过」、审核人空、审核时间非空）；统一入口 8080 提供 toggle；创建配置 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED=true`（分组 AUDIT）后 toggle=true，提交驾驶证进入待审核(2)，一键 400「人工审核开关开启时不能批量自动通过。」且证件保持待审核；管理员带意见拒绝 204（状态 4、意见「照片模糊」、审核人为管理员）；配置禁用后 toggle=false，被拒驾驶证重提自动通过（固定意见、审核人空）；重新启用后新提交从业资格证进入待审核，管理员通过 204（状态 3、审核人为管理员、保留人工意见「证件有效」）；第二司机两份证件在开关开启时进入待审核（pendingCount=2），关闭开关后保持待审核，一键自动通过返回 `approvedCount=2`（两份均状态 3、固定意见、审核人空、审核时间非空），pendingCount 归零并写入 `DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计；再次一键返回 0；收尾配置 IsEnabled=false 保持默认自动通过 |
| 司机证件审核模块端到端（2027-01-01，30 项断言通过） | 管理员后台登录；`GET /api/admin/driver-certificates` 列表含刘飒遗留待审核证件与脱敏手机号（138****8000）；司机姓名模糊/状态/时间范围筛选生效；新司机建档提交身份证审核后完整手机号精确命中、部分号码空集；`pageNumber=0`、`pageSize=101`、非法状态、非法排序字段均 400；普通用户 403「无权查询司机证件审核列表。」；拒绝缺意见 400、带意见拒绝 204（状态 4、意见去空白、审核人为管理员）；刘飒证件审核通过 204（状态 3）；已拒绝再审核 400 |
| 后台货源列表与文件管理页面端到端（统一入口 `http://localhost:8080`，2027-01-01，59/59 项通过） | `cityrelay-api`、`cityrelay-web` 重建后均 `healthy`；`GET /api/admin/freights` 未认证 401、普通用户 403「无权查询后台货源列表。」且写 `FREIGHT`/`ACCESS_DENIED` 失败审计、管理员与临时审核员（`13900008802`，分配 `PLATFORM_AUDITOR`）200；字段集断言（36 字段，无地址/联系人/电话/密文）、默认 Id 倒序、四种关键字（货源编号/标题/货物名称/货主昵称）、货源状态与审核状态及组合筛选计数、版本/编号/创建时间/发布时间排序、分页回页、7 种非法参数 400；文件上传后管理员全量/按上传人 ID/分类/状态筛选、普通用户仅本人且他人上传人筛选被忽略、管理员与审核员下载内容一致、审核员删他人文件 403「无权删除该文件。」、管理员逻辑删除 204、重复删除 400「文件已删除。」、下载已删除 400、已删除状态筛选命中、删除成功与拒绝审计核对；`/admin/freights`、`/admin/files`、`/admin` SPA 回落 200；入口 bundle 引用新页面 chunk 且含「全部货源」「文件管理」等文案 |
| 货源列表操作列与后台上下架端到端（统一入口 `http://localhost:8080`，2027-01-01，65/65 项通过） | `cityrelay-api`、`cityrelay-web` 重建后均 `healthy`；未认证列表与状态变更 401；管理员 `13800138000` 后台登录 200，`me/permissions` 返回 8 权限码 + `roleCodes=["PLATFORM_ADMIN"]`；货主 `13987997881` 发布草稿货源「后台操作列E2E货源」，列表关键字命中且含 `rowVersion`、无敏感键；上架 204（招募中/审核通过/`publishedAt` 写入/历史 1 条「后台管理员上架。」`operatorType=2`/`rowVersion` 变化）→ 下架 204（`publishedAt` 不变）→ 重新上架 204（历史 2 条）→ 同状态幂等 204（历史不变）；`targetStatus=4`/`99`、空 `rowVersion` 400，旧 `rowVersion` 409，不存在 404，普通用户 403「无权变更货源状态。」；成功审计 `FREIGHT`/`FREIGHT_STATUS_CHANGE`/`FREIGHT`/`actorType=2`/`actionResult=1` 与失败审计 `ACCESS_DENIED` 核对通过；管理员调发布人接口仍 404 且状态与 `rowVersion` 未变；临时审核员 `13987997883`（`roleCodes=["PLATFORM_AUDITOR"]`）列表 200 但状态变更 403 且货源不变；`/admin/freights`、`/admin/files` SPA 200，入口 bundle 引用 `AdminFreightsView-*.js` 且 chunk 含「查看」「恢复上架」「不可操作」「货源详情」「需要平台管理员角色（PLATFORM_ADMIN）」「平台审核员仅可查看」「上架」「下架」 |
| `openspec validate --all --strict`（在 `docs/openspec` 下执行） | **35 / 35 通过**，0 失败（9 个基线 spec + 26 个活跃变更；2 个已归档变更：`2026-12-31-audit-actor-type-wording` 与 `2027-01-01-admin-write-operations`；`admin-freight-and-file-pages` 本轮追加 `REQ-FREIGHT-038`、`REQ-ADMIN-FE-017` 并更新 `REQ-FREIGHT-037`、`REQ-ADMIN-FE-015`，现含 ADDED `REQ-FREIGHT-037/038`、`REQ-ADMIN-FE-015/016/017`；此前 34/34 含 `vehicle-audit-auto-approve-toggle`：ADDED `REQ-DV-038/039`、`REQ-INFRA-023/024`、`REQ-ADMIN-FE-014`；此前 33/33 含 `freight-publishing-adjust`：MODIFIED `REQ-FREIGHT-002/004/011/012/013` + ADDED `REQ-FREIGHT-034/035/036`、`REQ-ADMIN-FE-012`；`vehicle-certificate-audit`：MODIFIED `REQ-DV-009` + ADDED `REQ-DV-031/032/033`、`REQ-ADMIN-FE-013`（`REQ-DV-033` 为车主端车辆证件管理页，同日补齐），同步 `admin-management-frontend` 的 `REQ-ADMIN-FE-002`；`admin-driver-certificate-audit`：ADDED `REQ-DV-034`、`REQ-ADMIN-FE-014`；`quotation-guidance-and-cert-auto-void`：ADDED `REQ-QUOTATION-016`、`REQ-DV-035`，MODIFIED `REQ-DV-005`；`driver-audit-auto-approve-toggle`：MODIFIED `REQ-DV-003`，ADDED `REQ-INFRA-014`；`driver-certificate-audit-auto-approve-toggle`：ADDED `REQ-DV-037`、`REQ-INFRA-020`） |
| `dotnet ef migrations has-pending-model-changes` | 无待变更（迁移 `20261231170712_ChangeFreightCargoTypeToText` 已生成，模型快照与迁移一致；2027-01-01 货源调整阶段与车辆证件审核阶段两次复测均输出 `No changes have been made to the model since the last migration.`；车辆证件审核未改动实体模型、无新迁移） |
| EF Core 模型 vs R3.1 基线比对（重建 `CityRelay_EfModel`，DB08 后复测） | 复测时点 0 处差异；对象计数两侧一致 25/354/56/95/72/66；`02_建库后结构核验.sql` 25 张表全部 OK。**此后新增 3 处经批准差异**：`Drivers.UserId` 唯一约束 → 过滤唯一索引 `UX_Drivers_UserId_Active`（差异报告第 13 节）；`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL`（差异报告第 14 节）；`Freights.CargoType` → `NVARCHAR(50) NULL`（差异报告第 15 节）；上述变更后尚未重建模型库重跑比对脚本，下次比对预期 3 处已登记差异 |

最终目标：

在完整遵守《城际物流平台 V1.0》既定业务范围、OpenSpec 与 R3.1 数据库基线的前提下，完成一期信息撮合平台的开发与验证（后端业务服务与 Web API、前端核心主流程与后台管理页面、后台货源列表（含操作列）与文件管理独立页面、本地容器化部署均已落地，剩余前端测试与工具链及 OpenSpec 变更归档；成交解除审核已由订单管理页承载）。
