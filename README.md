# CityRelay（城际物流平台 V1.0）

面向个人货主与个人司机的货运信息撮合平台。一期只实现"信息撮合"，**成交记录（`FreightDeals`）仅代表撮合达成，不代表运输订单或运输履约**。

核心业务闭环：个人用户注册/登录 → 司机资料及车辆准备 → 货主发布货源 → 货主自行上架 → 司机浏览有权查看的货源 → 司机报价 → 双方议价 → 货主接受报价 → 生成成交记录。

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
>
> 2026-12-31 经项目负责人批准（`driver-reregistration`）：`Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 调整为过滤唯一索引 `UX_Drivers_UserId_Active ON dbo.Drivers(UserId) WHERE DriverStatus <> 3`，对应迁移 `20261231113100_DriverReregistration`；R3.1 建库脚本未改动。现行结构与基线的该 1 处已批准差异见差异报告第 13 节。
>
> 2026-12-31 经项目负责人批准（`password-login`）：`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL` 保存登录密码摘要（PBKDF2-HMAC-SHA256，带随机盐），对应迁移 `20261231131429_AddUserPasswordHash`；R3.1 建库脚本未改动。该 1 处已批准差异见差异报告第 14 节。
>
> 2027-01-01 经项目负责人批准（`freight-publishing-adjust`）：`Freights.CargoType` 由 `TINYINT NULL` 调整为 `NVARCHAR(50) NULL`（选填文本），对应迁移 `20261231170712_ChangeFreightCargoTypeToText`；R3.1 建库脚本未改动。该 1 处已批准差异见差异报告第 15 节。

### 2.2 `docs/openspec/` — OpenSpec 基线、变更与配套文档

- 基线规范：[project.md](docs/openspec/project.md)、[docs/01-项目范围与业务流程.md](docs/openspec/docs/01-项目范围与业务流程.md) 至 [docs/09-AI开发交接指南.md](docs/openspec/docs/09-AI开发交接指南.md)（含技术架构、模块表清单、R3.1 结构基线、约束索引、事务并发、安全规范、已知限制与交接指南）。
- 能力基线 `specs/`（9 项）：`account-and-access`、`role-and-permission`、`driver-and-vehicle`、`freight-publishing`、`quotation-and-negotiation`、`deal-record`、`file-config-audit`、`database-baseline`、`frontend-admin`。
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
  - [admin-management-frontend](docs/openspec/changes/admin-management-frontend/proposal.md)：**已完成（后台前端，2026-12-31）**，后台审核管理（车辆/司机/货源待审核列表、通过/拒绝、司机平台侧禁用与恢复正常）、角色权限（角色、权限、用户角色）、系统配置、审计日志页面；后端新增 `GET /api/rbac/me/permissions` 当前用户有效权限码查询与 2 项集成测试；前端按权限码控制后台菜单与页面入口（含 `design.md`、`tasks.md` 及 spec delta，6 条新增需求）。
  - [admin-portal-separation](docs/openspec/changes/admin-portal-separation/proposal.md)：**已完成（后台独立入口，2026-12-31）**，后端新增 `POST /api/auth/admin/login` 后台专用登录（校验账户正常且至少具备一个经启用角色获得的启用权限，否则 403 且不建会话）与 5 项集成测试；前端新增独立登录页 `/admin/login` 与独立布局 `AdminLayout`，`/admin/**` 路由独立守卫，普通端 `AppLayout` 与 `/login` 彻底移除后台菜单与后台路由；入口仍为同域 `http://localhost:8080/admin/`（含 `design.md`、`tasks.md` 及 spec delta，3 条新增需求：REQ-AUTH-009、REQ-ADMIN-FE-007～008）。
  - [driver-reregistration](docs/openspec/changes/driver-reregistration/proposal.md)：**已完成（司机档案，2026-12-31）**，司机注销后可重新建立独立新档案（新 `DriverNo`、状态正常、审核未提交，旧注销档案保留为历史，不继承证件与审核）；`Drivers.UserId` 唯一约束调整为过滤唯一索引 `UX_Drivers_UserId_Active WHERE DriverStatus<>3`（迁移 `20261231113100_DriverReregistration`，经项目负责人批准）；当前档案与资格判定取最新档案、指定司机货源仅按当前未注销档案判定、本人报价与成交按全部司机档案查询、已注销档案不参与审核；前端司机档案页注销态提供「重新建立司机档案」入口、司机证件页注销态提示并禁用维护（含 `design.md`、`tasks.md` 及 spec delta：MODIFIED `REQ-DV-001` + ADDED `REQ-DV-027`）。
  - [password-login](docs/openspec/changes/password-login/proposal.md)：**已完成（账户认证，2026-12-31）**，登录与后台登录改为密码登录（`POST /api/auth/login`、`POST /api/auth/admin/login` 请求体新增必填 `password`），注册必须设置密码（6–64 位）；`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL` 保存 PBKDF2-HMAC-SHA256 带盐单向摘要（迁移 `20261231131429_AddUserPasswordHash`，经项目负责人批准）；启动种子为存量无密码账号写入初始密码 `123456`（可由 `Security:DefaultUserPassword` 覆盖，已有密码不覆盖）；前端登录页/注册页增加密码输入与确认密码（含 `design.md`、`tasks.md` 及 spec delta：MODIFIED `REQ-AUTH-004` + ADDED `REQ-AUTH-013`）。
  - [driver-certificate-driver-selection](docs/openspec/changes/driver-certificate-driver-selection/proposal.md)：**已完成（司机证件，2026-12-31）**，新增 `GET /api/drivers/mine`（本人全部司机档案，含已注销历史档案，最新在前）；司机证件页新增「所属司机」选择（本人全部档案、默认最新未注销档案，切换后按所选档案加载证件），新增证件弹窗选择所属司机（仅未注销档案）并按所选 `driverId` 关联创建，已注销档案只读（含 `design.md`、`tasks.md` 及 spec delta：MODIFIED `REQ-DV-004` + ADDED `REQ-DV-028`）。
  - [admin-data-lists](docs/openspec/changes/admin-data-lists/proposal.md)：**已完成（后台数据列表，2026-12-31）**，后端新增三个后台只读列表接口：`GET /api/admin/users`（`RBAC_MANAGE`，分页/关键字/账户状态筛选/排序，登录身份仅脱敏展示，关键字按完整身份值 HMAC 精确匹配）、`GET /api/admin/drivers`（`DRIVER_AUDIT`，含已注销历史档案，展示当前状态、审核状态与状态更新时间，支持状态筛选与排序；状态变更复用 `PUT /api/drivers/{driverId}/platform-status`）、`GET /api/admin/deals`（`DEAL_MANAGE`，成交记录分页/关键字/成交状态筛选/排序）；无权限写 `ACCESS_DENIED` 失败审计；新增集成测试 9 项；前端新增后台用户列表 `/admin/users`、司机列表 `/admin/drivers`（含禁用/恢复正常）与订单列表 `/admin/deals` 页面并接入 `AdminLayout` 菜单（含 `design.md`、`tasks.md` 及 spec delta，4 条新增需求）。
  - [admin-driver-detail](docs/openspec/changes/admin-driver-detail/proposal.md)：**已完成（后台司机详情，2026-12-31）**，后端新增 `GET /api/admin/drivers/{driverId}`（`DRIVER_AUDIT`），返回司机档案字段、所属用户摘要（含脱敏登录身份）与该司机名下全部证件（按 `DriverId` 精确过滤、当前版本在前，无证件为空列表），司机不存在 404、非法 ID 400、无权限 403 并写 `DRIVER`/`ACCESS_DENIED`/`DRIVER` 失败审计；前端司机列表操作列新增「详细」按钮，弹窗展示司机信息与证件信息（无证件时明确展示「暂时无」），并校验返回详情与所选司机一致；新增集成测试 3 项；不新增权限码、无新迁移（含 `design.md`、`tasks.md` 及 spec delta，2 条新增需求：`REQ-DV-030`、`REQ-ADMIN-FE-011`）。
  - [freight-publishing-adjust](docs/openspec/changes/freight-publishing-adjust/proposal.md)：**已完成（货源调整，2027-01-01）**，货物类型 `CargoType` 改为选填文本（`TINYINT NULL` → `NVARCHAR(50) NULL`，迁移 `20261231170712_ChangeFreightCargoTypeToText`，登记为差异报告第 15 节经批准差异）；起点/终点省、市编码改为下拉选择题（`regions.ts`，34 个省级行政区与下属地级行政区 6 位代码，字段名不变）；取消管理员审核，由发布人本人自行上架（`PUT /api/freights/{freightId}/status` `targetStatus = 3`），移除提交审核/通过/拒绝/待审核分页端点与后台货源审核页，保留本人上架历史查询；前端详情与我的货源新增「上架」入口；新增/调整集成测试；含 `design.md`、`tasks.md` 及 spec delta：MODIFIED `REQ-FREIGHT-002/004/011/012/013` + ADDED `REQ-FREIGHT-034/035/036`、`REQ-ADMIN-FE-012`。
  - [vehicle-certificate-audit](docs/openspec/changes/vehicle-certificate-audit/proposal.md)：**已完成（车辆证件审核链路与后台审核页，2027-01-01）**，`VehicleCertificateService`/`IVehicleCertificateService` 新增提交审核、审核通过、审核拒绝与待审核分页（`VEHICLE_AUDIT` 权限 + `ACCESS_DENIED` 失败审计，拒绝必填意见）；新增 `VehicleCertificateController`（`api/vehicle-certificates`）提供新增/修改/换发/提交审核/待审核分页/通过/拒绝/详情/按车辆查询端点；被拒绝证件修改后清空审核意见、审核人与审核时间；前端新增 `VehicleCertificateAuditPanel.vue` 并在 `AdminAuditView` 增加「车辆证件审核」标签页（`VEHICLE_AUDIT`）；车主端新增「车辆证件」管理页 `VehicleCertificatesView.vue`（参照司机证件页：车辆选择、新增/修改/换发/提交审核、禁用/注销车辆收敛维护入口，2027-01-01 同日补齐）；新增集成测试 21 项；无数据库结构变更、无新迁移；含 `design.md`、`tasks.md` 及 spec delta：MODIFIED `REQ-DV-009` + ADDED `REQ-DV-031/032/033`、`REQ-ADMIN-FE-013`，并同步 `admin-management-frontend` 的审核管理标签页描述。
- [quotation-guidance-and-cert-auto-void](docs/openspec/changes/quotation-guidance-and-cert-auto-void/proposal.md)：**已完成（报价资格反馈与司机证件老版本自动作废，2027-01-01）**，`DriverQualificationCheckDto` 新增 `Guidance` 补充指引字段（13 条「未满足原因 + 指引」文案映射）、`DriverQualificationDto` 新增 `ExpiringCertificates` 30 天内到期非阻断提醒，报价被拒消息聚合全部失败项原因与指引；`CreateNewVersionAsync` 换发时老版本待审核自动作废为已拒绝并写入固定意见「提交新版本，老版本自动作废」（审核人为空，前端显示「系统自动」）；前端货源详情页资格明细对话框（逐项原因/指引/「前往处理」路由跳转）、提交阻断与后端兜底提示、司机证件页作废记录标注；存量卡单一次性收敛（司机证件 Id 3）；新增集成测试 5 项；无数据库结构变更、无新迁移；含 `design.md`、`tasks.md` 及 spec delta：ADDED `REQ-QUOTATION-016`、`REQ-DV-035`，MODIFIED `REQ-DV-005`。
- [admin-driver-certificate-audit](docs/openspec/changes/admin-driver-certificate-audit/proposal.md)：**已完成（后台司机证件审核模块，2027-01-01）**，`IAdminQueryService`/`AdminQueryService` 新增 `GetDriverCertificatesPageAsync`（`GET api/admin/driver-certificates`，`DRIVER_AUDIT` 权限 + `ACCESS_DENIED` 失败审计；司机姓名模糊、手机号完整号码 HMAC 精确匹配、证件状态与更新时间范围筛选、白名单排序与分页；返回司机与所属用户摘要及脱敏手机号）；前端新增 `DriverCertificateAuditPanel.vue` 并在 `AdminAuditView` 增加「司机证件审核」标签页（列表/详情预览与审核记录/通过/拒绝，拒绝必填意见，`rowVersion` 透传）；审核操作复用既有 `api/driver-certificates` 端点；新增集成测试 10 项；无数据库结构变更、无新迁移；含 `design.md`、`tasks.md` 及 spec delta：ADDED `REQ-DV-034`、`REQ-ADMIN-FE-014`。
- [driver-audit-auto-approve-toggle](docs/openspec/changes/driver-audit-auto-approve-toggle/proposal.md)：**已完成（司机档案审核开关，2027-01-01）**，新增系统配置键 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`，入口为后台既有「系统配置」页），**默认状态为关闭（自动审核通过）**：配置缺失、禁用、取值非法或为 false 时司机提交资料事务内自动审核通过，固定意见「无需人工审核，系统自动通过」、审核人为空、审核历史记 `Approved`（复用枚举值 2）；取值 true 时按现有人工审核流程处理；新增 `SystemConfigurationReader` 实时读取；新增 `GET api/driver-audits/toggle` 与 `POST api/driver-audits/auto-approve-pending`（一键自动通过存量待审核，`DRIVER_AUDIT` 权限，开关开启时 400，写 `DRIVER_AUDIT_AUTO_APPROVE` 审计）；前端 `DriverAuditPanel` 开关提示条与一键按钮（二次确认）；新增集成测试 6 项（既有 6 项人工流程用例显式播种开关配置适配默认自动通过）；无数据库结构变更、无新迁移、无新权限码；含 `design.md`、`tasks.md` 及 spec delta：MODIFIED `REQ-DV-003`，ADDED `REQ-INFRA-014`。
- [driver-certificate-audit-auto-approve-toggle](docs/openspec/changes/driver-certificate-audit-auto-approve-toggle/proposal.md)：**已完成（司机证件审核开关，2027-01-01）**，新增系统配置键 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`，入口为后台既有「系统配置」页），**默认状态为关闭（自动审核通过）**：配置缺失、禁用、取值非法或为 false 时司机提交证件审核事务内自动审核通过，固定意见「无需人工审核，系统自动通过」、审核人为空；取值 true 时按现有人工审核流程处理（提交进入待审核）；新增 `GET api/driver-certificates/toggle`（返回开关状态与当前待审核数量）与 `POST api/driver-certificates/auto-approve-pending`（一键自动通过当前版本存量待审核，`DRIVER_AUDIT` 权限，开关开启时 400，写 `DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计）；前端 `DriverCertificateAuditPanel` 开关提示条与一键按钮（二次确认、提示数量）、司机端证件页提交后自动通过提示；新增集成测试 7 项（既有 4 项依赖「提交→待审核」的用例显式播种开关配置适配默认自动通过）；无数据库结构变更、无新迁移、无新权限码；含 `design.md`、`tasks.md` 及 spec delta：ADDED `REQ-DV-037`、`REQ-INFRA-020`。
- [vehicle-audit-auto-approve-toggle](docs/openspec/changes/vehicle-audit-auto-approve-toggle/proposal.md)：**已完成（车辆资料与车辆证件审核开关，2027-01-01）**，新增系统配置键 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 与 `VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`），**默认关闭（自动审核通过）**——配置缺失、禁用、取值非法或为 false 时提交车辆资料/车辆证件审核自动通过（固定意见「无需人工审核，系统自动通过」、审核人为空；车辆资料同事务写 Approved 审核记录）；取值 true 恢复人工审核流程（提交进入待审核）；新增 `GET api/vehicle-audits/toggle`、`POST api/vehicle-audits/auto-approve-pending`、`GET api/vehicle-certificates/toggle`（含当前版本待审核数量）、`POST api/vehicle-certificates/auto-approve-pending`（`VEHICLE_AUDIT` 权限，开关开启 400，写 `VEHICLE_AUDIT_AUTO_APPROVE` / `VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE` 审计）；后台「审核管理」页新增需 `SYSTEM_CONFIG_MANAGE` 的「审核开关」控制区（集中切换司机/车辆四个开关，写入复用系统配置接口）；车辆审核与车辆证件审核面板增加提示条与一键自动通过按钮，车主端提交后自动通过提示；新增集成测试 13 项（车辆资料 6、车辆证件 7），既有依赖「提交→待审核」用例显式播种开关配置；无数据库结构变更、无新迁移、无新权限码；含 `design.md`、`tasks.md` 及 spec delta：ADDED `REQ-DV-038/039`、`REQ-INFRA-023/024`、`REQ-ADMIN-FE-014`。
- [admin-freight-and-file-pages](docs/openspec/changes/admin-freight-and-file-pages/proposal.md)：**已完成（后台货源列表与文件管理独立页面，2027-01-01）**，后端新增 `GET /api/admin/freights`（`FREIGHT_AUDIT` 权限 + `FREIGHT`/`ACCESS_DENIED`/`FREIGHT` 失败审计；关键字匹配货源编号/标题/货物名称/货主昵称、货源状态与审核状态筛选、白名单排序与分页；列表项不含地址、联系人、电话与密文，返回 `rowVersion` 仅用于状态变更并发控制）与 `PUT /api/admin/freights/{freightId}/status`（`FREIGHT_AUDIT` 权限 + `PLATFORM_ADMIN` 角色双重校验，仅支持上架（含暂停恢复）与下架，写 `FREIGHT_STATUS_CHANGE` 成功审计 / `ACCESS_DENIED` 失败审计，`rowVersion` 并发冲突 409）；`GET /api/rbac/me/permissions` 新增返回当前用户启用角色编码 `roleCodes`；前端新增 `/admin/freights`（货源列表：筛选、服务端排序分页、省市名称映射、期望价与审核状态展示，末尾固定「操作」列提供「查看」详情弹窗与按状态展示的「上架」/「恢复上架」/「下架」，已过期/已成交显示「不可操作」，非 `PLATFORM_ADMIN` 或过期货源禁用并 `title` 提示）与 `/admin/files`（复用既有 `GET /api/files`、`GET /api/files/{id}/content`、`DELETE /api/files/{id}`：分类/状态/上传人 ID 筛选、下载、二次确认逻辑删除，已删除只读、存储异常仅可删、无上传入口）；`AdminLayout` 菜单与 `AdminIndexView` 入口同步；新增集成测试 4 项并补充查询/权限断言；无数据库结构变更、无新迁移、无新权限码；含 `design.md`、`tasks.md` 及 spec delta：ADDED `REQ-FREIGHT-037`、`REQ-FREIGHT-038`、`REQ-ADMIN-FE-015`、`REQ-ADMIN-FE-016`、`REQ-ADMIN-FE-017`。

- 已归档变更 `changes/archive/`：
  - [2026-12-31-audit-actor-type-wording](docs/openspec/changes/archive/2026-12-31-audit-actor-type-wording/proposal.md)：审计操作人类型措辞对齐，REQ-INFRA-010 的操作人类型表述统一为全称「平台后台管理员」（2026-12-31 归档，delta 已并入基线 spec）。
  - [2027-01-01-admin-write-operations](docs/openspec/changes/archive/2027-01-01-admin-write-operations/proposal.md)：**后台管理员写操作（用户禁用恢复、代注销与订单取消/解除处置，2026-12-31 归档）**，新增 `PUT /api/admin/users/{userId}/status`（`RBAC_MANAGE`，支持禁用、恢复正常与代用户注销，`rowVersion` 并发、禁止禁用或注销当前登录账户、已注销不可变更、禁用与注销撤销会话且代注销保留登录身份，写 `USER_STATUS_CHANGE` 成功审计 / 无权限写 `ACCESS_DENIED` 失败审计）；用户列表返回 `rowVersion`；前端用户管理页增加「禁用」/「恢复正常」/「注销」操作，订单管理页接入既有 `POST /api/deals/{dealId}/cancel|close-confirm|close-reject`（取消成交、确认解除、拒绝解除，原因必填、备注可选）；新增集成测试 7 项；不新增权限码、无新迁移（delta 已并入基线 `specs/account-and-access/spec.md` 与新建 `specs/frontend-admin/spec.md`：`REQ-AUTH-015`、`REQ-ADMIN-FE-010`）。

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
- **用户与身份认证**：`AuthService`（注册/登录/Refresh Token 轮换/重放防护/退出/撤销/过期）+ `SecurityCryptoService`（HMAC-SHA256 检索摘要、AES-256-GCM 加密、SHA-256 Token 哈希、HS256 JWT 签发）+ `AuthController`。**密码登录（2026-12-31）**：注册必须设置密码（6–64 位），密码仅以 `PasswordHasher`（PBKDF2-HMAC-SHA256、16 字节随机盐、10 万次迭代、固定时间比较，格式 1+4+16+32=53 字节）摘要存于 `Users.PasswordHash`；登录与后台登录均校验密码（缺失/错误/账号未设密码一律拒绝，错误提示「登录账号或密码错误。」）；`UserPasswordSeeder` 在启动时为存量无密码账号写入初始密码 `123456`（可由 `Security:DefaultUserPassword` 覆盖，已有密码不覆盖、幂等）。
- **认证管道**：JWT Bearer 认证/授权中间件已接入 `Program.cs`（校验参数与签发参数同源于 `JwtTokenValidationFactory`，限定 HS256）；默认授权策略要求已认证用户，注册/登录/刷新/健康检查显式匿名；`AccountStatusMiddleware` 使禁用或注销账户的既有令牌立即失效。
- **授权时间规则**：`DriverVehicleAuthorizationPeriodRules` 使用半开区间 `[StartAt, EndAt)`，`EndAt = NULL` 表示无预设结束时间，强制 UTC 时间与区间合法性校验。
- **司机车辆授权服务**：`IDriverVehicleAuthorizationService` / `DriverVehicleAuthorizationService` 实现授权创建与撤销，包含司机、车辆、操作人及车主资格校验、授权区间重叠检查；使用 `Serializable` 事务与 SQL Server `sp_getapplock`（锁资源 `DriverVehicle:{driverId}:{vehicleId}`）防止并发冲突。
- **车辆管理**：`VehicleManagementService`（创建/查询/修改/禁用/注销，基于 `VehicleStatus`）与 `VehicleCertificateService`（证件版本管理、`IsCurrent` 版本、提交审核/审核通过/审核拒绝/待审核分页、拒绝后修改清空审核信息、RowVersion 并发保护；审核按 `VEHICLE_AUDIT` 权限码判定，无权限写入 `ACCESS_DENIED` 失败审计并拒绝）。`VehicleCertificateController`（`api/vehicle-certificates`）提供新增、修改、换发、提交审核、待审核分页、通过、拒绝、详情与按车辆查询全部版本接口。
- **车辆资料审核**：`IVehicleAuditService` / `VehicleAuditService` 已实现提交审核、通过、拒绝、待审核分页与审核历史；车辆状态更新与审核历史新增同事务提交，提交与审核均以 `RowVersion` 做并发检查。**审核操作与待审核列表按 `VEHICLE_AUDIT` 权限码判定**（RBAC），无权限写入 `ACCESS_DENIED` 失败审计并拒绝。
- **EF Core Migration**：初始 Migration `20261230091620_InitialCreate` 已按对齐后的模型重新生成（25 张表，快照与当前模型一致），并已在 SQL Server 实际执行验证，与 R3.1 基线逐项比对差异归零；后续迁移 `20261231113100_DriverReregistration`（2026-12-31）将 `Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 替换为过滤唯一索引 `UX_Drivers_UserId_Active ON (UserId) WHERE DriverStatus <> 3`（经项目负责人批准，见差异报告第 13 节）；再后续迁移 `20261231131429_AddUserPasswordHash`（2026-12-31）为 `Users` 新增可空列 `PasswordHash VARBINARY(512) NULL`（经项目负责人批准，见差异报告第 14 节）；最新迁移 `20261231170712_ChangeFreightCargoTypeToText`（2027-01-01）将 `Freights.CargoType` 由 `TINYINT NULL` 调整为 `NVARCHAR(50) NULL`（经项目负责人批准，见差异报告第 15 节）。
- **用户资料与登录身份**：`IUserProfileService` / `UserProfileService` 实现资料查询与修改、登录身份绑定与解绑（至少保留一个身份）、账户注销（撤销全部会话但保留身份绑定，避免同一身份重复注册账户）。
- **司机档案管理**：`IDriverManagementService` / `DriverManagementService` 实现建立档案（同一用户最多一份未注销档案、生成唯一 `DriverNo`；注销后允许重新建立独立新档案，旧档案保留为历史）、查询本人当前档案（取最新一份）、查询本人全部司机档案（`GetListByUserIdAsync` / `GET api/drivers/mine`，含已注销历史档案，最新在前）、修改资料（强制重置审核状态为未提交并清除审核痕迹）、业务状态变更，写操作使用 `RowVersion` 乐观并发。**状态变更权限归属（已确认）**：用户侧自助入口只允许本人注销，禁用与恢复正常属于平台侧动作，自助接口直接拒绝；注销前校验该司机名下不存在未结束的车辆授权。**平台侧状态入口**：`ChangeStatusByPlatformAsync`（`PUT api/drivers/{driverId}/platform-status`）仅支持禁用与恢复正常，要求 `DRIVER_AUDIT` 权限、校验 `RowVersion`，成功写 `DRIVER_STATUS_CHANGE` 审计。**注销后重新建立（2026-12-31）**：`CreateAsync` 仅当存在未注销档案（正常/禁用）时拒绝，已注销后创建新档案；`GetByUserIdAsync` 与 `DriverQualificationService` 取最新档案；`FreightBrowseService` 指定司机可见仅按当前未注销档案判定；`QuotationManagementService` 与 `FreightDealService` 按该用户全部司机档案过滤本人报价/成交历史；待审核列表排除已注销档案且拒绝审核已注销档案
- **司机资料审核**：`IDriverAuditService` / `DriverAuditService` 实现提交审核、通过、拒绝、待审核分页与审核历史；司机状态更新与 `DriverAuditRecords` 新增同事务提交，重新提交使用独立的 `Resubmitted` 动作。**审核操作与待审核列表按 `DRIVER_AUDIT` 权限码判定**（RBAC），司机证件审核同用该权限码；无权限写入 `ACCESS_DENIED` 失败审计并拒绝；待审核列表排除已注销档案，审核已注销档案被拒绝（2026-12-31）。
- **司机证件管理**：`IDriverCertificateService` / `DriverCertificateService` 实现证件新增、修改、换发新版本、提交审核、通过、拒绝与版本列表查询；证件号码以 AES-256-GCM 密文保存并附带密钥 HMAC-SHA256 摘要用于查重，明文不落库；换发保留旧版本且不改写其审核结果；证件正反面附件为选填，提交附件时校验文件存在、分类、状态与归属；证件审核按 `DRIVER_AUDIT` 权限码判定。**所属司机选择（2026-12-31）**：前端司机证件页支持选择所属司机（头部下拉列出本人全部档案，默认最新未注销档案，切换后按所选档案加载证件；新增证件弹窗「所属司机」仅列未注销档案并按所选 `driverId` 关联创建，创建后切换到该档案；已注销档案只读）。
- **司机资格判定**：`IDriverQualificationService` / `DriverQualificationService` 输出司机报价资格结论与逐项依据（账户状态、档案存在性、司机状态、审核状态、必要证件）；未审核、已拒绝与已过期的证件一律不参与判定（规则见 `DriverQualificationRules`）。**一期必备证件（已确认）为身份证 + 驾驶证**，从业资格证非必备项，系统仍支持其管理与审核。
- **货源档案管理**：`IFreightManagementService` / `FreightManagementService` 实现发布货源（唯一 `FreightNo`、初始版本 1、状态草稿）、查询本人货源与分页、修改货源、货源业务状态变更（上架、暂停、恢复、下架、置过期）；起点地址、终点地址、装货电话、卸货电话以 AES-256-GCM 密文存储；修改采用全量替换语义，敏感字段未携带时保留原值；修改货源不再重置审核状态（已上架货源保持招募中与审核通过）；货物类型 `CargoType` 为选填文本（`NVARCHAR(50)`，去除首尾空白，空值归一为 `NULL`，超过 50 字符拒绝）。装货时间类型、定价模式、货源可见范围为必填枚举，服务层在写库前校验取值合法性（基线 `CHECK` 约束只接受 1–3）。
- **货源自行上架与上架历史**：取消管理员审核，发布人本人通过 `PUT /api/freights/{freightId}/status`（`targetStatus = 3`）上架本人货源（草稿、下架、待审核 → 招募中；暂停 → 恢复不改变审核状态与发布时间）；上架时审核状态置为通过、首次写入 `PublishedAt` 并新增一条 `FreightAuditRecords`（动作 `Approved`、操作人类型 `NormalUser`、备注「发布人自行上架。」）；已过期或指定司机可见但名单为空的货源拒绝上架，非发布人（含平台后台账号）返回 404。`IFreightAuditService` / `FreightAuditService` 仅保留本人货源上架与审核历史查询（非本人返回空列表）；提交审核、审核通过、审核拒绝、待审核分页端点与后台货源审核页面已移除。`FreightStatus.PendingAudit` 与 `FREIGHT_AUDIT` 权限码保留以兼容基线。
- **指定司机名单**：`IFreightTargetService` / `FreightTargetService` 实现添加、移除与查询指定司机；公开可见的货源拒绝维护名单；司机不存在或已注销时拒绝添加；同一司机不可重复添加；指定司机模式下名单为空时拒绝上架。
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
- **后台 RBAC 权限判定与管理（DB03）**：`PlatformPermissionCodes` 定义 8 个模块级权限码（`VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`SYSTEM_CONFIG_MANAGE`、`AUDIT_LOG_VIEW`、`RBAC_MANAGE`）；`PlatformRoleAuthorization.HasPermissionAsync` 沿 `UserRoles → Roles(启用) → RolePermissions → Permissions(启用且编码匹配)` 判定；`RbacRules` 定义默认角色映射（`PLATFORM_ADMIN` 全部 8 个，`PLATFORM_AUDITOR` 6 个不含系统配置与 RBAC 管理）。`RbacSeeder` 在启动时幂等补齐角色/权限/默认映射（已撤销的默认权限不回填），并可按 `Rbac:BootstrapAdminUserIds`（环境变量 `Rbac__BootstrapAdminUserIds`）授予首个管理员（写系统审计）。`IRbacService` / `RbacService` 实现角色与权限查询/创建/修改/启停、角色权限与用户角色分配/撤销，全部要求 `RBAC_MANAGE`，拒绝写失败审计，角色修改与启停使用 `RowVersion` 并发，成功写操作与审计同事务提交。`PlatformRoleAuthorization.HasAnyPermissionAsync` 判断用户是否经启用角色获得至少一个启用权限，用于后台专用登录的前置校验。
- **后台数据列表（2026-12-31，`admin-data-lists`）**：`IAdminQueryService` / `AdminQueryService` 与 `AdminController`（`api/admin`）提供三个后台只读列表。`GET api/admin/users` 要求 `RBAC_MANAGE`，关键字匹配用户编号、昵称或按完整登录身份值 HMAC 精确检索，支持账户状态筛选、分页（`pageSize` 1–100）与白名单排序；列表项返回用户编号、昵称、账户状态、脱敏登录身份（如 `139****2222`、`a***@example.com`）、后台角色编码、注册时间、最近登录时间与更新时间，不返回明文、密文或摘要。`GET api/admin/drivers` 要求 `DRIVER_AUDIT`，返回全部司机档案（含已注销历史档案），列表项含司机编号、司机姓名、所属用户、当前状态、审核状态、状态更新时间（`Drivers.UpdatedAt`）与 `rowVersion`，支持关键字、当前状态与审核状态筛选及排序；司机状态变更复用 `PUT api/drivers/{driverId}/platform-status`（仅正常 ↔ 禁用，已注销不可变更，写 `DRIVER_STATUS_CHANGE` 审计）。`GET api/admin/deals` 要求 `DEAL_MANAGE`，一期「订单」即撮合成交记录 `FreightDeals`，支持关键字、成交状态筛选、分页与按金额等字段白名单排序，返回货源/货主/司机/车辆快照与成交信息。三个列表接口未携带有效令牌返回 401，无权限返回 403 并写入各模块 `ACCESS_DENIED` 失败审计（`RBAC`/`USER`、`DRIVER`/`DRIVER`、`DEAL`/`FREIGHT_DEAL`），非法分页、筛选或排序参数返回 400；不新增权限码、不改数据库结构。**司机详情（2026-12-31，`admin-driver-detail`）**：新增 `GET api/admin/drivers/{driverId}`（`DRIVER_AUDIT`），返回司机档案字段（含最近审核人 ID 与 `rowVersion`）、所属用户摘要（用户编号、昵称、账户状态与脱敏登录身份）与该司机名下全部证件（证件编号、类型、状态、版本、签发日期、到期日期、证件号码是否已设置、正反面文件 ID、审核意见；按 `DriverId` 精确过滤、当前版本在前，无证件返回空数组），不返回证件号码明文、密文或摘要；司机不存在返回 404「司机档案不存在。」，司机 ID 非法返回 400「司机 ID 必须大于 0。」，无权限返回 403「无权查看后台司机详情。」并写 `DRIVER`/`ACCESS_DENIED`/`DRIVER` 失败审计；无新权限码、无数据库结构变更。
- **Web API**：`GET /health`、`GET /api/health`、认证接口（注册/登录/刷新/退出与后台管理专用登录 `POST api/auth/admin/login`）、车辆、车辆审核与车辆证件接口（`api/vehicle-certificates`，含提交审核、待审核分页、通过/拒绝）、用户资料与身份接口、司机档案（含 `GET api/drivers/mine` 本人全部档案）/司机审核（含 `POST api/driver-audits/{driverId}/submit` 提交审核与 `GET api/driver-audits/{driverId}/history` 审核历史）/司机证件接口、司机平台侧状态接口（`PUT api/drivers/{driverId}/platform-status`）、货源档案（含自行上架状态变更）/货源上架历史/指定司机/货源附件/货源浏览接口、报价提交/改价/议价/还价/接受议价/接受/拒绝/撤回/详情/列表/历史接口、成交详情/按货源查询/成交历史/申请解除/确认解除/拒绝解除/管理员取消接口、文件上传/详情/列表/内容下载/删除接口（`api/files`）、系统配置创建/修改/详情/分页接口（`api/system-configs`）、审计日志查询接口（`api/audit-logs`）、后台角色与权限管理接口（`api/rbac`，15 个端点：角色查询/创建/修改/启停、权限查询/创建/修改/启停、角色权限查询/分配/撤销、用户角色查询/分配/撤销、当前用户有效权限码查询 `GET api/rbac/me/permissions`）；后台数据列表接口（`api/admin/users`、`api/admin/drivers`、`api/admin/deals`、货源列表 `api/admin/freights` 与司机详情 `api/admin/drivers/{driverId}`）与后台写操作接口（`api/admin/users/{userId}/status`、`api/admin/freights/{freightId}/status`）；`WeatherForecastController` 模板残留已清理。
- **后台管理员写操作（2026-12-31，`admin-write-operations`，已归档）**：`IAdminUserService` / `AdminUserService` 与 `AdminController` 新增 `PUT api/admin/users/{userId}/status?targetStatus=&rowVersion=`（要求 `RBAC_MANAGE`）。支持禁用（`targetStatus=2`）、恢复正常（`1`）与代用户注销（`3`）；已注销账户返回 400「已注销用户不能变更状态。」，不能禁用当前登录账户（400「不能禁用当前登录的账户。」）、不能注销当前登录账户（400「不能注销当前登录的账户。」），目标状态与当前一致时幂等返回 204；以 `Users.RowVersion` 做并发控制（过期令牌 409），成功变更刷新 `Users.UpdatedAt` 并写 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计（摘要分别含「后台禁用」「后台注销」「后台恢复…为正常状态」）；禁用与注销时同时撤销该用户全部未撤销会话，既有访问令牌立即被账户状态校验中间件拦截（401），刷新与登录失败；代注销沿用本人注销口径，保留登录身份绑定且不可逆，原登录身份不能再次注册（400「该登录身份已存在，不能重复注册。」）；无权限调用返回 403「无权变更用户账户状态。」并写 `ACCESS_DENIED` 失败审计。用户列表项新增 `rowVersion` 字段。订单管理页写操作复用既有 `POST api/deals/{dealId}/cancel`（生效中或解除待确认 → 已关闭）、`close-confirm`（解除待确认 → 已取消）与 `close-reject`（解除待确认 → 生效中），均要求 `DEAL_MANAGE`、原因必填（≤500）、备注可选（≤500），成交状态机与既有审计（`DEAL_ADMIN_CANCEL`、`DEAL_CLOSE_CONFIRM`、`DEAL_CLOSE_REJECT`）不变；不新增权限码、无数据库结构变更。
- **前端工程（首期与后台管理，2026-12-31）**：`src/cityrelay-web` 采用 Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite。`api/http.ts` 统一封装令牌注入、401 单飞刷新与请求重放、错误消息提取与提示、`silent` 静默请求与携带令牌的 Blob 下载；`api/index.ts` 封装全部业务接口；`types/enums.ts` 与 `types/models.ts` 对齐后端枚举与 DTO；`stores/auth.ts` 管理登录态、用户资料、当前司机档案与当前用户有效权限码（`loadPermissions` / `hasPermission` / `hasAnyPermission` / `hasAdminAccess`，登录态切换时重置），普通登录 `login` 与后台专用登录 `adminLogin` 分离；路由守卫保护普通业务页面（未登录跳 `/login` 并保留 `redirect`）与后台页面（`/admin/**` 需登录且持有后台权限码，否则跳 `/admin/login` 并携带 `redirect` / `forbidden`，已登录管理员访问 `/admin/login` 自动进入 `/admin`）；普通端 `AppLayout` 仅展示前台业务入口（建立司机档案后才显示司机证件与货源浏览），不包含任何后台菜单与 `/admin/**` 路由；后台使用独立登录页 `/admin/login` 与独立布局 `AdminLayout`，仅展示按权限码过滤的后台菜单（用户管理需 `RBAC_MANAGE`，司机管理需 `DRIVER_AUDIT`，订单管理需 `DEAL_MANAGE`，审核管理需任一 `VEHICLE_AUDIT`/`DRIVER_AUDIT`/`FREIGHT_AUDIT`，角色权限需 `RBAC_MANAGE`，系统配置需 `SYSTEM_CONFIG_MANAGE`，审计日志需 `AUDIT_LOG_VIEW`），退出登录返回 `/admin/login`，`http.ts` 在 `/admin` 路径登录失效时跳转 `/admin/login`。已落地页面：登录/注册（密码登录，注册含确认密码）、工作台（含报价资格逐项判定）、个人资料（昵称、头像、登录身份、注销账户）、司机档案（建档/修改/提交审核/注销/审核历史、注销态重新建立新档案）、司机证件（所属司机选择、新增/修改/换发/提交审核、注销态只读提示）、车辆列表与详情（新增/修改/状态变更/提交审核/审核历史）、车辆证件（所属车辆选择、新增/修改/换发/提交审核、禁用/注销车辆维护入口收敛与只读提示、无车辆引导创建）、我的货源（分页、上架/暂停/恢复/下架）、货源发布与修改（货物类型选填文本、省/市编码下拉联动选择、数值单位配对、装货时间联动、定价联动、UTC 时间转换、`RowVersion`）、货源详情（上架/审核历史/收到的报价接受与拒绝与议价/成交记录/附件/指定司机）、货源浏览与详情（筛选分页、按权限展示敏感字段、报价资格提示、提交报价、我的报价）、报价详情（司机侧与货主侧操作、报价历史）、成交详情（成交历史、申请解除）、我的文件（上传/下载/删除）、后台独立登录（`/admin/login`，调用后台登录接口，无注册入口）、后台管理索引（按权限跳转首个可访问模块）、审核管理（车辆/司机资料与车辆/司机证件待审核分页与筛选列表、通过/拒绝、司机平台侧禁用与恢复正常；司机证件审核页支持司机姓名、完整手机号、证件状态与时间范围筛选及详情预览与审核记录查看；货源审核标签页已移除）、角色权限（角色管理、权限管理、用户角色）、系统配置（筛选分页/新建/编辑）、审计日志（多条件筛选/分页/详情）与 404。后台数据列表页面（2026-12-31，`admin-data-lists`）：用户管理 `/admin/users`（关键字/账户状态筛选、脱敏登录身份与后台角色列、服务端排序与分页）、司机管理 `/admin/drivers`（关键字/当前状态/审核状态筛选，展示当前状态与状态更新时间，支持按状态「禁用」/「恢复正常」并携带 `rowVersion`，「已注销」不可变更）、订单管理 `/admin/deals`（成交记录列表、关键字与成交状态筛选、金额等排序与分页）；`AdminLayout` 菜单与 `AdminIndexView` 入口已接入，无对应权限码时提示且不发起请求。后台写操作（2026-12-31，`admin-write-operations`，已归档）：用户管理页按状态提供「禁用」/「恢复正常」/「注销」（二次确认、携带 `rowVersion`、当前登录账户的禁用与注销按钮不可用、已注销显示「不可变更」）；订单管理页按成交状态提供「取消成交」「确认解除」「拒绝解除」（弹窗填写必填原因 ≤500 字与可选备注，成功后刷新列表，终态显示「已终结」）。司机管理页（2026-12-31，`admin-driver-detail`）操作列新增「详细」按钮，弹窗展示司机信息（司机 ID、编号、姓名、当前状态、审核状态、状态更新时间、所属用户与账户状态、脱敏登录身份、最近审核意见/时间/审核人 ID、创建时间）与证件信息表格（证件编号、证件类型、状态、版本、签发日期、有效期至、证件号码是否已设置、证件照片上传情况、审核意见），未关联任何证件时证件信息区域明确展示「暂时无」；弹窗按所选司机 ID 请求详情，校验返回详情 ID 与所选司机一致并丢弃过期响应。后台货源列表与文件管理页面（2027-01-01，`admin-freight-and-file-pages`）：货源管理 `/admin/freights`（`FREIGHT_AUDIT`，列表：关键字/货源状态/审核状态筛选、服务端排序与分页、省市名称映射、期望价与审核状态展示，末尾固定「操作」列提供「查看」详情弹窗（只读，不含地址与联系方式）与按状态展示的「上架」/「恢复上架」/「下架」按钮：已过期/已成交显示「不可操作」，非 `PLATFORM_ADMIN` 或缺权限时按钮禁用并 `title` 提示，过期货源禁用上架并提示，操作均二次确认，失败后刷新列表同步 `rowVersion`）；文件管理 `/admin/files`（`FILE_MANAGE`，复用既有文件接口：分类/状态/上传人 ID 筛选、下载、二次确认逻辑删除，已删除只读、存储异常仅可删、无上传入口）；`AdminLayout` 菜单与 `AdminIndexView` 入口已接入。开发环境由 Vite 将 `/api` 与 `/health` 代理到 `http://localhost:5237`，未改动后端 CORS。

**尚未实现**：前端单元测试/E2E 测试与 ESLint、Prettier 工具链。说明：后台文件管理已由独立页面 `/admin/files` 承载（2027-01-01）；司机证件审核已并入后台「审核管理」页；货源列表已由独立页面 `/admin/freights` 承载（2027-01-01，含查看详情与上架/恢复上架/下架操作列，仅平台管理员可执行写操作，平台审核员只读）；成交解除审核（确认解除/拒绝解除）与取消成交已由后台「订单管理」页承载，是否另设独立页面待确认。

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

**本机验证记录（2027-01-01 货源列表操作列完成后最新，12-29/12-30/12-31 记录见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md)）**：

| 项目 | 结果 |
| --- | --- |
| `dotnet build CityRelay.sln --no-incremental` | 成功，0 错误、0 警告（2027-01-01 货源列表操作列阶段以 `dotnet build CityRelay.sln` 复跑；更早后台货源列表与文件管理页面阶段以 `dotnet build CityRelay.sln` 复跑；更早车辆证件审核阶段 `--no-incremental` 复跑 46.89s） |
| `CityRelay.UnitTests` | **134 通过 / 0 失败 / 0 跳过**（总计 134；须显式传入 `--settings src/CityRelay.IntegrationTests/.runsettings`，否则依赖测试库的 19 项车辆用例会被标记跳过；含报价规则 21 项、成交规则 12 项、文件规则 8 项、系统配置规则 6 项、审计规则 5 项、RBAC 规则 6 项、`PasswordHasherTests` 4 项；2027-01-01 货源列表操作列阶段复跑通过） |
| `CityRelay.IntegrationTests` | **398 通过 / 0 失败 / 0 跳过**（2027-01-01 货源列表操作列阶段全量复跑，24m09s；较上轮 394 新增 4 项：`AdminFreightServiceTests` 的 `ChangeStatus_AsAdmin_ShouldPublishResumeAndOffline_WithHistoryAndAudit`、`ChangeStatus_ShouldDenyAuditorAndNormalUser_AndWriteFailureAudit`、`ChangeStatus_ShouldRejectInvalidStatesExpiredMissingTargetAndMissingFreight`、`ChangeStatus_ShouldValidateParametersAndConcurrency`，并补充 `AdminQueryServiceTests` 列表 `rowVersion` 与 `RbacServiceTests` `roleCodes` 断言，定向 30/30 通过）。此前 **394 通过 / 0 失败 / 0 跳过**（2027-01-01 后台货源列表与文件管理页面阶段全量复跑，23m21s；较上轮 391 新增 3 项：`AdminQueryServiceTests` 的 `GetFreightsPage_ShouldReturnFreightFieldsWithFiltersSortingAndPaging`、`GetFreightsPage_ShouldAllowAuditorAndDenyNormalUser`、`GetFreightsPage_ShouldRejectInvalidParameters`，后台查询定向 15/15 通过）。此前 **391 通过 / 0 失败 / 0 跳过**（2027-01-01 车辆审核开关阶段全量复跑，24m08s；较上轮 378 新增 13 项后总计 391 项，定向 42/42 通过——`VehicleAuditServiceTests` 14 项、`VehicleCertificateAuditTests` 21 项、`VehicleCertificateAutoApproveToggleTests` 7 项）。更早 **378 通过 / 0 失败 / 0 跳过**（总计 378；较上轮 371 项新增 7 项：`DriverCertificateServiceTests` 司机证件审核开关 7 项；更早较 371 新增 6 项：`DriverAuditServiceTests` 审核开关 6 项；更早较 360 新增 5 项：资格反馈 Guidance 2 项、换发自动作废 2 项、报价被拒消息聚合 1 项；上一轮较 350 新增 `DriverCertificateAuditQueryTests` 10 项；上一轮较 329 新增 `VehicleCertificateAuditTests` 21 项；覆盖认证链路、JWT 管道 6 项、车辆、用户资料、司机（含注销重建 7 项与列表查询 2 项）、货源、报价 26 项、成交 27 项、DB13 文件/系统配置/审计/成交审计 31 项、DB03 RBAC、后台专用登录 6 项、后台查询 22 项（12+10）） |
| 前端 `npx vue-tsc --noEmit -p tsconfig.json`（`src/cityrelay-web`） | 0 错误（2027-01-01 货源列表操作列阶段复验） |
| 前端 `npm run build`（`src/cityrelay-web`） | 成功（类型检查 + Vite 构建，产物 `dist/`，含货源发布/编辑页货物类型选填文本与省市编码下拉联动、货源详情与我的货源「上架」入口、后台审核页车辆/司机资料审核与车辆/司机证件审核标签页、车主端「车辆证件」管理页、货源详情页报价资格明细对话框与到期提醒、后台审核管理页「审核开关」控制区、后台司机/车辆审核与车辆/司机证件审核面板开关提示条与一键自动通过按钮、车主端车辆资料与证件提交自动通过提示、司机端证件提交自动通过提示、后台货源管理 `/admin/freights`（含操作列与货源详情弹窗）与文件管理 `/admin/files` 独立页面；2027-01-01 货源列表操作列阶段复跑，11.58s，产物 `AdminFreightsView-lWTj-fhm.js` 12.90 kB） |
| 前端开发代理冒烟（后端 http 5237 + Vite 5173） | 首页 200；`/health` 经代理返回后端 `Healthy`；`/api/vehicles`、`/api/rbac/roles` 未认证 401；空登录请求 400 |
| 后端 Docker 镜像构建（`dotnet publish -c Release -o publish` 后 `docker-compose build`） | 成功构建 `cityrelay-api:local`（基于 `mcr.microsoft.com/dotnet/aspnet:10.0`，非 root 用户，8080 端口） |
| 后端容器运行验证（`cityrelay-api`，宿主机 5237 → 容器 8080，`Production` 环境） | 货源列表操作列阶段重新发布并重建镜像后容器 `healthy`；启动日志显示 `No migrations were applied. The database is already up to date.`（既有四条迁移已应用，本轮无结构变更），无错误；`GET /health` 200；经统一入口 `GET /` 200、`/admin/freights` 与 `/admin/files` 200、未认证 `GET /api/admin/freights` 401、未认证 `PUT /api/admin/freights/{id}/status` 401 |
| 前端 Docker 镜像构建（`npm run build` 后 `docker-compose build cityrelay-web`） | 成功构建 `cityrelay-web:local`（基于 `nginx:1.27-alpine`，仅复制 `dist/` 与 `nginx/default.conf`，暴露 80） |
| 前端容器与反向代理验证（`cityrelay-web`，宿主机 8080 → 容器 80） | 货源列表操作列阶段重建镜像后容器 `healthy`；`GET /` 200（`text/html`）；`/admin/freights` 与 `/admin/files` 200 回落 `index.html`；产物 `AdminFreightsView-*.js` 含「全部货源」「货源编号」「审核状态」「查看」「货源详情」「上架」「恢复上架」「下架」「不可操作」「需要平台管理员角色（PLATFORM_ADMIN）」「平台审核员仅可查看」等文案、`AdminFilesView-*.js` 含「文件管理」「上传人 ID」等文案，入口 JS 引用两页面 chunk；静态资源长缓存、gzip 与安全响应头保持不变；经代理访问 `/health` 200、`/api/**` 行为不变 |
| 后台管理前端联调验证（2026-12-31，统一入口 `http://localhost:8080`） | `cityrelay-api` 与 `cityrelay-web` 重建后均 `healthy`；管理员（`13800138000`，userId=5）`GET /api/rbac/me/permissions` 返回 200 与全部 8 个权限码；经代理 `GET /api/rbac/roles`、`/api/rbac/permissions`、`/api/vehicle-audits/pending`、`/api/driver-audits/pending`、`/api/freight-audits/pending`、`/api/system-configs`、`/api/audit-logs` 均 200；`GET /api/rbac/roles/1/permissions`、`/api/rbac/users/5/roles` 200；普通用户（`13800138001`，userId=6）`GET /api/rbac/me/permissions` 返回 `{"permissionCodes":[]}`、访问 `/api/rbac/roles`、`/api/audit-logs`、`/api/vehicle-audits/pending` 均 403；未认证 `/api/rbac/me/permissions` 401；`/admin`、`/admin/audits`、`/admin/rbac`、`/admin/configs`、`/admin/audit-logs` SPA 回落 200 |
| 后台独立登录联调验证（2026-12-31，统一入口 `http://localhost:8080`） | `cityrelay-api` 与 `cityrelay-web` 重建后均 `healthy`；`POST /api/auth/admin/login`：管理员（`13800138000`，userId=5）200、普通用户（`13800138001`）403「当前账号不具备后台管理权限，无法登录后台。」、不存在身份 400「登录身份不存在或凭证无效。」；管理员令牌 `GET /api/rbac/me/permissions` 200 返回全部 8 个权限码、`GET /api/rbac/roles` 200；普通登录入口 `POST /api/auth/login` 对普通用户与管理员均 200；`/admin`、`/admin/login`、`/admin/audits`、`/admin/rbac`、`/admin/configs`、`/admin/audit-logs` SPA 回落 200；入口 JS 含 `/api/auth/admin/login` 与后台登录路由 |
| 司机注销后重新建立档案端到端验证（2026-12-31，统一入口 `http://localhost:8080`） | 新注册用户（`13987543233`，userId=7）：`POST /api/drivers` 200（driverId=2，`D20261231115306F8354DB686`）；`GET /api/drivers/current` 状态 1、审核 1；注销 `PUT /api/drivers/2/status?targetStatus=3` 204；`current` 状态 3；资格判定不通过（失败项含「司机状态正常」）；再次 `POST /api/drivers` 200（新 driverId=3、新 DriverNo，状态 1、审核 1）；新档案资格失败项不含「司机状态正常」，仅「司机资料审核通过」「必要证件有效」；未注销时重复建立 400「该用户已存在司机主资料，不能重复建立。」；旧档案 `GET /api/drivers/2` 200 且仍为已注销状态；`current` 已切换为新档案 |
| 密码登录端到端验证（2026-12-31，统一入口 `http://localhost:8080`） | 登录缺 `password` 400（模型校验 `Password` 必填）；管理员 `13800138000` 错误密码 400「登录账号或密码错误。」；管理员 `13800138000` + `123456` 经 `/api/auth/login` 与 `/api/auth/admin/login` 均 200（userId=5），令牌 `GET /api/rbac/me/permissions` 200（8 个权限码）；存量普通用户 `13800138001` + `123456` 普通登录 200（userId=6）、后台登录 403「当前账号不具备后台管理权限，无法登录后台。」；注册新用户（`13901835775`，userId=8，密码 `Passw0rd!`）200，正确密码登录 200、错误密码 400；注册短密码 400「密码长度需为 6 至 64 个字符。」；存量司机用户 `13987543233` + `123456` 登录 200（userId=7） |
| 司机证件选择所属司机端到端验证（2026-12-31，统一入口 `http://localhost:8080`） | 存量司机用户 `13987543233`（userId=7）+ `123456` 登录 200；`GET /api/drivers/mine` 200 返回 2 份档案且最新在前：`[(3, 状态1 正常), (2, 状态3 已注销)]`；按所选正常档案 `GET /api/driver-certificates/drivers/3` 200；已注销档案 `GET /api/driver-certificates/drivers/2` 200（只读查看）；为已注销档案新增证件 400「已注销司机档案不能新增证件。」；按所选正常档案新增证件 `POST /api/driver-certificates/drivers/3` 200（证件 id=1，`GET /api/driver-certificates/1` 返回 `driverId=3`、当前版本、证件号码已设置），该档案证件列表可见、已注销档案证件列表不含该证件；普通用户 `13800138001`（userId=6）`GET /api/drivers/mine` 200 返回 `[]`，查询他人档案证件与为他人档案新增证件均 404「司机档案不存在或无权操作。」 |
| 后台用户/司机/订单列表端到端验证（2026-12-31，统一入口 `http://localhost:8080`） | `cityrelay-api` 与 `cityrelay-web` 重建后均 `healthy`，启动日志无迁移应用（无新迁移）；管理员 `13800138000` 后台登录 200；未认证 `GET /api/admin/users` 401；普通用户 `13800138001` 访问 `/api/admin/users`、`/api/admin/drivers`、`/api/admin/deals` 均 403（「无权查询后台用户列表。」「无权查询后台司机列表。」「无权查询后台订单列表。」）；管理员 `GET /api/admin/users` 200（total=8，身份脱敏如 `139****5775`、`138****8000`、`LOCAL p***6`，角色含 `PLATFORM_ADMIN`）、按完整手机号 `keyword=13987543233` 返回 1 条（userId=7）、按昵称排序 200；`GET /api/admin/drivers` 200（total=4，含已注销 2 条）、`driverStatus=3` 筛选 total=2、`keyword=司机乙` total=1、`sortBy=updatedAt&sortOrder=desc` 生效；`PUT /api/drivers/3/platform-status?targetStatus=2` 204 → `driverStatus=2` 筛选命中 driver id=3 且 `updatedAt` 刷新为 `2026-12-31T14:47:38.068Z` → `targetStatus=1` 204 恢复正常且 `updatedAt` 刷新为 `2026-12-31T14:47:38.179Z`；`GET /api/admin/deals` 200（本地库无成交记录，total=0）；`sortBy=unknown` 400「不支持的排序字段。」 |
| 后台管理员写操作与代注销端到端验证（2026-12-31，统一入口 `http://localhost:8080`） | 重新发布并重建后 `cityrelay-api`、`cityrelay-web` 均 `healthy`（启动日志「No migrations were applied. The database is already up to date.」）；管理员登录 200、普通用户 `13800138001` 登录 200；禁用/恢复闭环（既有验证）：禁用 204 → 既有令牌 `/api/users/me` 401「账户已被禁用或注销。」、重新登录 400「当前账户已被禁用或注销，无法登录。」→ 恢复 204 后重新登录 200；自禁用 400「不能禁用当前登录的账户。」、空 `rowVersion` 400、过期 `rowVersion` 409「数据已被其他操作修改，请刷新后重试。」、普通用户调用状态变更 403「无权变更用户账户状态。」；订单写接口未认证 401、普通用户 403「无权执行成交管理操作。」、空原因 400「取消成交必须填写原因。」、不存在成交 404「成交记录不存在。」；代注销闭环（本次实测，注册一次性用户 `13998732721`，userId=10）：普通用户调用代注销 403「无权变更用户账户状态。」、管理员注销自己 400「不能注销当前登录的账户。」、空 `rowVersion` 400、代注销 204 → 既有访问令牌 `/api/users/me` 401「账户已被禁用或注销。」、刷新令牌 401「刷新令牌已失效或已被轮换，禁止重放。」、重新登录 400「当前账户已被禁用或注销，无法登录。」、管理列表该用户状态 3 且脱敏登录身份 `139****2721` 保留、`rowVersion` 已变化、已注销恢复 `targetStatus=1` 与再次注销 `targetStatus=3` 均 400「已注销用户不能变更状态。」、原登录身份重新注册 400「该登录身份已存在，不能重复注册。」、审计查询 `USER_STATUS_CHANGE` 1 条摘要「后台注销用户账户 …」且越权尝试写 `ACCESS_DENIED` 失败审计 1 条。本地库无成交记录，成交状态流转与审计由既有集成测试覆盖 |
| 后台司机详情端到端验证（2026-12-31，统一入口 `http://localhost:8080`） | 重新发布并重建后 `cityrelay-api`、`cityrelay-web` 均 `healthy`；注册一次性司机用户并建立司机档案（driverId=5 关联驾驶证、driverId=6 无证件）：未认证 `GET /api/admin/drivers/5` 401；普通用户访问该接口 403「无权查看后台司机详情。」；管理员访问 driverId=5 200（`id=5`、`driverStatus=1`、`auditStatus=1`、`userId=11`、`userStatus=1`、脱敏身份 `137****6111`、`certificates` 1 条：`certificateType=2`、`hasCertificateNumber=true`、`issueDate=2024-03-01`、`expiryDate=2030-03-01`、`isCurrent=true`、`certificateStatus=1`，响应不含手机号与证件号码明文）；访问 driverId=6 200 且 `certificates=[]`（不混入其他司机证件）；不存在司机 `99999999` 404「司机档案不存在。」；非法 ID `0` 400「司机 ID 必须大于 0。」；列表关键字「详情E2E」返回 `[6, 5]` 与详情归属一致 |
| 货源调整端到端验证（2027-01-01，真实容器，30/30 项通过） | 注册 E2E 货主与另一用户，登录管理员 `13800138000` 与司机 `13987543233`；创建货源（`cargoType = "  冷链货物  "` → 保存为 `冷链货物`，`originProvinceCode=310000`/`originCityCode=310100`/`destinationProvinceCode=330000`/`destinationCityCode=330100`），草稿 `freightStatus=1`、`auditStatus=1`；`cargoType` 为 `null` 或纯空白保存为 `null`；51 字符返回 400「货物类型长度不能超过 50 个字符。」；非发布人与管理员上架返回 404「货源不存在或无权操作。」；发布人 `PUT /api/freights/{id}/status` `targetStatus=3` 204 → 详情招募中/审核通过/`publishedAt` 已写入；`GET /api/freight-audits/{id}/history` 1 条（`auditAction=2`、`previousAuditStatus=1`、`currentAuditStatus=3`、`operatorType=1`、备注「发布人自行上架。」）；司机端 `/api/freight-browse` 可见并可读详情；下架 204 → 重新上架 204 且 `publishedAt` 不变、历史 2 条；修改 `cargoType` 为「普货」后版本 1→2 且仍招募中/审核通过；旧端点 `POST /api/freight-audits/{id}/submit|approve|reject` 与 `GET /api/freight-audits/pending` 均 404；指定司机可见无名单上架 400；非发布人查询历史返回 `[]` |
| 车辆证件审核端到端验证（2027-01-01，真实容器，46/46 项通过） | 管理员 `13800138000` 后台登录；注册 E2E 车主与他人；车主 `POST /api/vehicles` 创建正常车辆（`vehicleStatus=1`、`auditStatus=1`）并 `POST /api/vehicle-certificates/vehicles/{id}` 创建行驶证（默认 `certificateStatus=1`、`isCurrent=true`、`hasCertificateNumber=true`、`auditRemark=null`）；未提交状态审核 400「证件当前不在待审核状态」；非本人查询/提交 404「车辆证件不存在或无权操作」；车主提交审核 204 → 状态 2；管理员 `GET /api/vehicle-certificates/pending` 200 含该项且字段齐全（证件编号、类型、车牌号、车辆编号、车主用户、证件号码标记、签发/到期日期、提交时间、`rowVersion`）；车主调 pending 403「无权执行车辆证件审核操作」、他人调 approve/reject 403；管理员拒绝无意见 400「审核拒绝必须填写审核意见」且状态保持待审核；带空白包裹意见 `  照片不清晰  ` 拒绝 204 → 状态 4、`auditRemark=照片不清晰`、`auditedByUserId` 为管理员、`auditedAt` 已写入；车主修改被拒绝证件 204 → 状态 1 且审核意见/审核人/审核时间全部清空、新到期日生效；重新提交 204 且 `rowVersion` 变化，旧 `rowVersion` 审核 409「数据已被其他操作修改，请刷新后重试。」，新 `rowVersion` 通过 204 → 状态 3、`auditRemark=证件有效`；已通过再提交 400「当前证件状态不允许提交审核」、再审核 400「证件当前不在待审核状态」；换发新版本 → 旧版本 `isCurrent=false` 保持已通过、新版本 `isCurrent=true` 未提交，历史版本提交 400「历史版本证件不允许提交审核」、审核 400「历史版本证件不允许审核」，新版本提交并通过 204；不存在证件审核 404「车辆证件不存在」；待审核分页 `pageNumber=0`、`pageSize=101` 均 400；禁用车辆（`targetStatus=2`）后该车证件提交审核 400「车辆当前状态不允许提交证件审核」、禁用车辆新增证件 400「只有正常状态的车辆才能新增证件」 |
| 车主端车辆证件页闭环验证（2027-01-01，真实容器，13/13 项通过） | 前端重建镜像后按页面实际调用序列执行：车主注册登录 → `GET /api/vehicles`（页面车辆数据源）→ 创建车辆 → 新增行驶证（新增弹窗保存，初始未提交）→ `GET /api/vehicle-certificates/vehicles/{id}`（表格数据源，1 条）→ 行按钮提交审核 204 → 刷新列表状态为待审核 → 管理员 `GET /api/vehicle-certificates/pending` 可见该证件且车牌号/类型/车主/`rowVersion` 齐全（total 由 1 增至 2）；容器 `healthy`、`/vehicles/certificates` 路由 200、产物含 `VehicleCertificatesView-*.js`；说明：脚本附加的「管理员名下无车辆」假设不成立（管理员名下有早期 E2E 遗留车辆 1 辆），属脚本前提错误而非页面缺陷，无车辆用户的空态引导逻辑与司机证件页同构且经类型检查 |
| 司机证件审核模块端到端验证（2027-01-01，真实容器，30 项断言通过） | 管理员后台登录查询 `GET /api/admin/driver-certificates`：列表含刘飒遗留待审核证件与脱敏手机号（138****8000 形态）；司机姓名模糊筛选、状态筛选（待审核/已通过）、时间范围筛选（未来区间空集、宽区间全量）生效；新注册司机建档并提交身份证审核后，完整手机号精确命中且脱敏形态正确、部分号码返回空集；`pageNumber=0`、`pageSize=101`、非法状态（9）、非法排序字段均 400；普通用户调用 403「无权查询司机证件审核列表。」；拒绝缺意见 400「审核拒绝必须填写审核意见。」、带空白包裹意见拒绝 204（状态 4、意见去空白、审核人为管理员）；刘飒遗留证件审核通过 204（状态 3）；已拒绝证件再审核 400；容器重建后 `/admin/audits` 200、产物含「司机证件审核」与 `admin/driver-certificates` |
| 后台货源列表与文件管理页面端到端验证（2027-01-01，真实容器，59/59 项通过） | `cityrelay-api` 与 `cityrelay-web` 重建后均 `healthy`；`GET /api/admin/freights` 未认证 401、普通用户 403（失败审计 `ACCESS_DENIED` 已写入）、管理员与审核员（临时分配 `PLATFORM_AUDITOR` 的 `13900008802`）200；列表字段集断言（36 字段，无地址/联系人/电话/密文）、默认按 Id 倒序、四种关键字（货源编号/标题/货物名称/货主昵称）筛选、货源状态与审核状态及组合筛选计数、版本/编号/创建时间/发布时间排序、分页回页、7 种非法参数（`pageNumber=0`、`pageSize=101`、非法枚举、非法 `sortBy`/`sortOrder`）400；文件管理链路：上传 PNG 后管理员全量/按上传人 ID/分类/状态筛选、普通用户列表仅本人且他人上传人筛选被忽略、管理员与审核员下载内容一致、审核员删除他人文件 403「无权删除该文件。」、管理员逻辑删除 204、重复删除 400「文件已删除。」、下载已删除文件 400、已删除状态筛选命中、删除成功与拒绝审计核对；`/admin/freights`、`/admin/files`、`/admin` SPA 回落 200，入口与 chunk 文案断言通过 |
| 货源列表操作列与后台上下架端到端验证（2027-01-01，真实容器，65/65 项通过） | 未认证 `GET /api/admin/freights` 与 `PUT /api/admin/freights/{id}/status` 401；管理员（`13800138000`）后台登录 200，`GET /api/rbac/me/permissions` 返回 8 个权限码且 `roleCodes=["PLATFORM_ADMIN"]`；新注册货主（`13987997881`）发布草稿货源「后台操作列E2E货源」，管理员列表关键字命中 1 条、字段含 `rowVersion` 且不含敏感键；管理员 `PUT /api/admin/freights/{id}/status?targetStatus=3` 204（状态招募中、审核通过、`publishedAt` 写入、上架历史 1 条「后台管理员上架。」且 `operatorUserId=adminId`、`operatorType=2`、`rowVersion` 变化）→ 下架 204（`publishedAt` 不变）→ 重新上架 204（历史 2 条）→ 同状态幂等 204（历史不变）；`targetStatus=4`（暂停）、`targetStatus=99`、空 `rowVersion` 400；旧 `rowVersion` 409；不存在货源 404；普通用户（`13987997882`）调用 403「无权变更货源状态。」；成功审计（`FREIGHT`/`FREIGHT_STATUS_CHANGE`/`FREIGHT`/`actorType=2`/`actionResult=1`，摘要含上架与下架）与失败审计（`ACCESS_DENIED`/`FREIGHT`/`FREIGHT`，摘要含「无权变更货源状态」）核对通过；管理员调用发布人接口 `PUT /api/freights/{id}/status` 仍 404「货源不存在或无权操作。」且状态与 `rowVersion` 未变；临时分配 `PLATFORM_AUDITOR` 的审核员（`13987997883`）`roleCodes=["PLATFORM_AUDITOR"]`，列表 200 但状态变更 403 且货源不变；`/admin/freights` 与 `/admin/files` SPA 200，入口 bundle 引用 `AdminFreightsView-*.js` 且 chunk 含「查看」「恢复上架」「不可操作」「货源详情」「需要平台管理员角色（PLATFORM_ADMIN）」「平台审核员仅可查看」「上架」「下架」文案 |
| 车辆资料与车辆证件审核开关端到端验证（2027-01-01，真实容器，75/75 项通过） | 详见当日日志：默认自动通过 → 开启开关待审核 → 开关开启时一键 400 → 关闭后一键消化存量 → 被拒重提自动通过 → 审计与权限校验 |
| R3.1 建库脚本（SQL Server 2025 隔离库 `CityRelay_R31_Verify`，12-29） | 执行成功，25 张表全部创建；`02_建库后结构核验.sql` 全部通过 |
| 初始 Migration `20261230091620_InitialCreate`（`CityRelay_Migration_Verify`，12-30） | 脚本实际执行成功；`02_建库后结构核验.sql` 全部通过；与基线逐项比对差异归零 |
| `openspec validate --all --strict`（OpenSpec CLI 2.2.0，在 `docs/openspec` 下执行） | **35/35 通过**（9 个基线 spec + 26 个活跃变更），0 失败；在本轮货源列表操作列追加后复验；活跃变更 `admin-freight-and-file-pages` 含 ADDED `REQ-FREIGHT-037/038`、`REQ-ADMIN-FE-015/016/017`；此前 34/34 通过，含 `vehicle-audit-auto-approve-toggle`（ADDED `REQ-DV-038/039`、`REQ-INFRA-023/024`、`REQ-ADMIN-FE-014`）、`driver-certificate-audit-auto-approve-toggle`（ADDED `REQ-DV-037`、`REQ-INFRA-020`）、`driver-audit-auto-approve-toggle`（MODIFIED `REQ-DV-003`，ADDED `REQ-INFRA-014`）；新增活跃变更 `quotation-guidance-and-cert-auto-void`（ADDED `REQ-QUOTATION-016`、`REQ-DV-035`，MODIFIED `REQ-DV-005` 换发自动作废）；新增活跃变更 `freight-publishing-adjust`（MODIFIED `REQ-FREIGHT-002/004/011/012/013` + ADDED `REQ-FREIGHT-034/035/036`、`REQ-ADMIN-FE-012`）；新增活跃变更 `vehicle-certificate-audit`（MODIFIED `REQ-DV-009` + ADDED `REQ-DV-031/032/033`、`REQ-ADMIN-FE-013`，同步 `admin-management-frontend` 的 `REQ-ADMIN-FE-002`）；新增活跃变更 `admin-driver-certificate-audit`（ADDED `REQ-DV-034`、`REQ-ADMIN-FE-014`）；同步 `freight-publishing-and-audit`、`admin-management-frontend`、`frontend-web-application` 中取消管理员审核的表述 |
| `dotnet ef migrations has-pending-model-changes` | 无待变更（迁移 `20261231170712_ChangeFreightCargoTypeToText` 已生成，模型快照与迁移一致；2027-01-01 货源调整阶段与车辆证件审核阶段两次复测均输出 `No changes have been made to the model since the last migration.`；车辆证件审核未改动实体模型、无新迁移） |
| EF Core 模型 vs R3.1 基线比对（2026-12-31 DB08 后重建 `CityRelay_EfModel` 复测） | 复测时点 **0 处差异**（TableDiff / ColumnDiff / ForeignKeyDiff / IndexDiff / CheckDiff 全为 0），对象计数两侧一致：25 表 / 354 列 / 56 外键 / 95 索引 / 72 CHECK / 66 默认约束。**此后新增 3 处经批准差异**：`Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 改为过滤唯一索引 `UX_Drivers_UserId_Active`（差异报告第 13 节）；`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL`（差异报告第 14 节）；`Freights.CargoType` 由 `TINYINT NULL` 调整为 `NVARCHAR(50) NULL`（差异报告第 15 节）；上述变更后尚未重建 `CityRelay_EfModel` 重跑比对脚本，下次模型比对时预期为 3 处已登记差异 |

> 结构层面已验证通过：模型库与迁移库均与 R3.1 基线逐项比对差异归零。已登记的经批准差异有：66 个默认值约束的命名（基线 `DF_Table_Column` vs EF 自动 `DF__Table__Column__hash`，取值语义等价，见 [差异报告](docs/database/06-R3.1建库核验与差异报告.md) 第 11.5 节）、`Drivers.UserId` 唯一约束调整为过滤唯一索引 `UX_Drivers_UserId_Active`（差异报告第 13 节）、`Users` 新增 `PasswordHash VARBINARY(512) NULL`（差异报告第 14 节）以及 `Freights.CargoType` 调整为 `NVARCHAR(50) NULL`（差异报告第 15 节）。目标部署环境仍需按 `docs/database/sql/README.md` 复验。

---

## 6. 开发约定

1. 行为或架构变更遵循 OpenSpec 工作流：在 `docs/openspec/changes/<change-name>/` 建立 `proposal.md`、`tasks.md`、相关 `specs/<capability>/spec.md` delta，必要时补充 `design.md`；实现与验证完成后再按归档流程并入基线 `specs/`，不得直接改写基线规范。详见 [docs/AGENTS.md](docs/AGENTS.md)。
2. 不得擅自扩大一期范围、修改已确定的 25 张表结构或业务状态编码；不得为代码方便改变数据库设计（经项目负责人批准的约束调整须在 OpenSpec 变更与差异报告中登记，例如 `driver-reregistration` 对 `Drivers.UserId` 唯一约束的调整、`password-login` 为 `Users` 新增 `PasswordHash` 列）。
3. 修改行为时同步补充自动化测试；未实际运行并检查结果，不得声称构建、测试、迁移或 OpenSpec 校验成功。
4. OpenSpec 校验方式：在 `docs/openspec` 目录执行 `openspec validate --all --strict`（`docs/openspec` 为 OpenSpec 根，配置见 `docs/openspec/config.yaml`）；基线 spec 须包含 `## Purpose`、`## Requirements`，每条 `### Requirement:` 至少有一个 `#### Scenario:`。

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
- [x] **P1** 后台管理前端页面与权限码入口（2026-12-31）：后端新增 `GET /api/rbac/me/permissions`（`MyPermissionsDto`、`IRbacService.GetMyPermissionsAsync`，仅需已登录账户正常，返回启用角色 + 启用权限的权限码集合，不写审计）与 2 项集成测试；前端 `stores/auth.ts` 增加权限码加载与判定、`AppLayout` 按权限码展示后台菜单、路由替换占位页；页面 `AdminIndexView`（按权限跳转）、`AdminAuditView` + 车辆/司机/货源审核面板（待审核分页、通过/拒绝、拒绝必填意见、司机禁用/恢复正常）、`AdminRbacView`（角色/权限/用户角色）、`AdminConfigView`、`AdminAuditLogView`（多条件筛选与详情）；`vue-tsc` 0 错误、`npm run build` 成功；容器重建后经 `http://localhost:8080` 验证管理员 8 权限码与各后台接口 200、普通用户权限码为空且后台接口 403；全量回归 130/289 通过。
- [x] **P1** 后台独立登录与页面隔离（2026-12-31）：后端 `PlatformRoleAuthorization.HasAnyPermissionAsync`、`IAuthService.AdminLoginAsync` / `AuthService` 与 `POST /api/auth/admin/login`（账户正常 + 至少一个经启用角色获得的启用权限，无权限 403 且不建会话/不更新登录时间；身份不存在或账户不可用 400）及 5 项集成测试；前端新增 `AdminLoginView`（独立登录页 `/admin/login`）与 `AdminLayout`（仅后台菜单、退出返回 `/admin/login`），`/admin/**` 独立路由组与守卫（未登录/无权限跳 `/admin/login`，管理员访问登录页进入 `/admin`），普通端 `AppLayout` 与 `/login` 移除后台菜单与路由，`http.ts` 后台路径失效跳 `/admin/login`；容器重建后经 `http://localhost:8080` 验证后台登录 200/403/400、后台路由回落 200、普通登录不变；全量回归 130/294 通过。
- [x] **P1** 司机注销后重新建立档案（2026-12-31）：`Drivers.UserId` 唯一约束 `UQ_Drivers_UserId` 调整为过滤唯一索引 `UX_Drivers_UserId_Active WHERE DriverStatus<>3`（迁移 `20261231113100_DriverReregistration`，经项目负责人批准）；`DriverManagementService.CreateAsync` 仅在存在未注销档案时拒绝、`GetByUserIdAsync` 与 `DriverQualificationService` 取最新档案、`FreightBrowseService` 指定司机可见仅按当前未注销档案、`QuotationManagementService` 与 `FreightDealService` 按该用户全部司机档案查询本人报价/成交历史、`DriverAuditService` 待审核排除已注销档案并拒绝审核；前端司机档案页注销态提供「重新建立司机档案」入口并隐藏修改按钮，司机证件页注销态提示并禁用维护；新增集成测试 10 项；容器重建后完成端到端验证（实测结果见验证记录）。
- [x] **P1** 密码登录（2026-12-31，`password-login`）：`Users` 新增可空列 `PasswordHash VARBINARY(512) NULL`（迁移 `20261231131429_AddUserPasswordHash`，经批准）；注册/登录/后台登录均校验密码（PBKDF2-HMAC-SHA256 带盐摘要）；启动种子为存量无密码账号写入初始密码 `123456`（管理员默认密码 `123456`，可由 `Security:DefaultUserPassword` 覆盖）；前端登录页/注册页增加密码输入；新增单元测试 4 项、集成测试 6 项。
- [x] **P1** 司机证件新增时选择所属司机（2026-12-31，`driver-certificate-driver-selection`）：新增 `GET /api/drivers/mine`（`IDriverManagementService.GetListByUserIdAsync`，本人全部司机档案，含已注销，最新在前）；司机证件页新增「所属司机」下拉与按所选档案加载证件，新增证件弹窗选择所属司机（仅未注销档案）并按所选 `driverId` 关联创建，已注销档案只读；新增集成测试 2 项；容器重建后端到端验证通过。
- [x] **P1** 后台用户、司机与订单列表（2026-12-31，`admin-data-lists`）：后端 `IAdminQueryService` / `AdminQueryService` 与 `AdminController` 新增 `GET /api/admin/users`（`RBAC_MANAGE`）、`GET /api/admin/drivers`（`DRIVER_AUDIT`）、`GET /api/admin/deals`（`DEAL_MANAGE`）三个只读分页列表（关键字、状态筛选、白名单排序，未授权 403 + `ACCESS_DENIED` 失败审计）；司机列表展示当前状态、状态更新时间（`Drivers.UpdatedAt`）与 `rowVersion`，状态变更复用 `PUT /api/drivers/{driverId}/platform-status`；前端新增 `/admin/users`、`/admin/drivers`（含禁用/恢复正常）、`/admin/deals` 页面并接入后台菜单与索引；新增集成测试 9 项；无新迁移。
- [x] **P1** 后台管理员写操作（2026-12-31，`admin-write-operations`，已归档）：新增 `IAdminUserService` / `AdminUserService` 与 `PUT /api/admin/users/{userId}/status`（`RBAC_MANAGE`，支持禁用、恢复正常与代用户注销、`rowVersion` 并发、禁止禁用或注销当前登录账户、已注销不可变更、禁用与注销撤销会话、代注销保留登录身份且不可逆，写 `USER_STATUS_CHANGE` 审计，无权限写 `ACCESS_DENIED` 失败审计）；用户列表返回 `rowVersion`；前端用户管理页增加「禁用」/「恢复正常」/「注销」，订单管理页接入取消成交、确认解除、拒绝解除（原因必填、备注可选）；新增集成测试 7 项；无新迁移；变更已归档至 `changes/archive/2027-01-01-admin-write-operations/`。
- [x] **P1** 后台司机详细操作（2026-12-31，`admin-driver-detail`）：后端新增 `GET /api/admin/drivers/{driverId}`（`DRIVER_AUDIT`），返回司机详情、所属用户脱敏身份与名下全部证件（按 `DriverId` 精确过滤、当前版本在前，无证件为空列表），司机不存在 404、非法 ID 400、无权限 403 + `ACCESS_DENIED` 失败审计；前端司机列表操作列新增「详细」按钮，弹窗展示司机信息与证件信息，无证件时明确展示「暂时无」，校验返回详情与所选司机一致并丢弃过期响应；新增集成测试 3 项；无新迁移。
- [x] **P1** 货源货物类型、地区选择与自行上架调整（2027-01-01，`freight-publishing-adjust`）：`Freights.CargoType` 改为 `NVARCHAR(50) NULL` 选填文本（迁移 `20261231170712_ChangeFreightCargoTypeToText`，差异报告第 15 节经批准）；起点/终点省、市编码改为基于 6 位行政区划代码的下拉选择题（字段名不变）；取消管理员审核，发布人本人通过 `PUT /api/freights/{freightId}/status`（`targetStatus = 3`）自行上架，上架置审核状态为通过、首次写 `PublishedAt` 并写入上架历史，移除提交/通过/拒绝/待审核分页端点与后台货源审核页；前端详情与我的货源新增「上架」入口；新增/调整集成测试，全量集成 329/329、单元 134/134、`openspec validate --all --strict` 28/28 通过；容器重建并完成端到端验证（30/30 项）。
- [x] **P1** 车辆证件审核链路与后台审核页（2027-01-01，`vehicle-certificate-audit`）：`VehicleCertificateService` 补齐提交审核、通过/拒绝与待审核分页（`VEHICLE_AUDIT` 权限、`ACCESS_DENIED` 失败审计、拒绝必填意见、`RowVersion` 并发），新增 `VehicleCertificateController`（`api/vehicle-certificates`），被拒绝证件修改后清空审核字段；前端新增 `VehicleCertificateAuditPanel.vue` 与后台「车辆证件审核」标签页；新增集成测试 21 项；无新迁移；`openspec validate --all --strict` 29/29 通过；容器重建并完成端到端验证（46/46 项）。
- [x] **P1** 车主端车辆证件管理页（2027-01-01，`vehicle-certificate-audit` 同日补齐）：新增 `VehicleCertificatesView.vue`（参照司机证件页同构：所属车辆下拉、证件列表与版本/状态展示、新增/修改/换发弹窗复用 `FileUploadField` 上传证件照、提交审核二次确认、禁用/注销车辆收敛维护入口并提示、无车辆引导创建）、路由 `/vehicles/certificates` 与侧边栏「车辆证件」入口；spec delta 追加 `REQ-DV-033`；`vue-tsc` 0 错误、`npm run build` 12.79s、容器重建后页面闭环 13/13 项通过。
- [ ] 前端单元测试 / E2E 测试与 ESLint、Prettier 工具链。
- [x] **P1** 后台司机证件审核模块（2027-01-01，`admin-driver-certificate-audit`）：后端 `GET api/admin/driver-certificates`（`DRIVER_AUDIT` + 失败审计；姓名模糊/手机号 HMAC 精确/状态/时间范围筛选与排序分页）；前端「司机证件审核」标签页（列表、详情预览与审核记录、通过/拒绝、拒绝必填意见）；新增集成测试 10 项；审核复用既有端点；无新迁移；容器重建并完成端到端验证（30 项断言通过，含刘飒遗留证件审核通过）。
- [x] **P1** 报价资格反馈与司机证件老版本自动作废（2027-01-01，`quotation-guidance-and-cert-auto-void`）：资格判定每检查项新增 `Guidance` 指引与 30 天到期 `ExpiringCertificates` 非阻断提醒，报价被拒消息聚合失败项与指引；换发时待审核老版本自动作废（已拒绝 + 固定意见「提交新版本，老版本自动作废」、审核人空显示「系统自动」）；前端货源详情页资格明细对话框（逐项原因/指引/前往处理路由）与提交阻断；存量卡单（司机证件 Id 3）一次性收敛；新增集成测试 5 项；无新迁移；容器重建并完成端到端验证（39 项断言通过）。
- [x] **P1** 司机档案审核开关（2027-01-01，`driver-audit-auto-approve-toggle`）：系统配置键 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`，**默认关闭（自动审核通过）**——提交事务内自动置已通过并写固定意见「无需人工审核，系统自动通过」（审核人空），取值 true 恢复现有人工审核流程；一键自动通过存量待审核端点（开关开启时 400、写审计）；后台司机审核面板提示条与一键按钮；新增集成测试 6 项；无新迁移；容器重建并完成端到端验证（44 项断言通过）。**部署注意：需要人工审核的环境必须在上线时创建该配置并置 `true`。**
- [x] **P1** 司机证件审核开关（2027-01-01，`driver-certificate-audit-auto-approve-toggle`）：系统配置键 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`，**默认关闭（自动审核通过）**——提交事务内自动置已通过并写固定意见「无需人工审核，系统自动通过」（审核人空），取值 true 恢复现有人工审核流程（提交进入待审核）；`GET api/driver-certificates/toggle` 返回开关状态与当前待审核数量，`POST api/driver-certificates/auto-approve-pending` 一键自动通过当前版本存量待审核（开关开启时 400、写审计）；后台司机证件审核面板提示条与一键按钮、司机端提交后自动通过提示；新增集成测试 7 项；无新迁移；容器重建并完成端到端验证（51 项断言通过）。**部署注意：需要人工审核的环境必须在上线时创建该配置并置 `true`。**
- [x] **P1** 车辆资料与车辆证件审核开关（2027-01-01，`vehicle-audit-auto-approve-toggle`）：系统配置键 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED`、`VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`，**默认关闭（自动审核通过）**——提交自动通过并写固定意见「无需人工审核，系统自动通过」（审核人空；车辆资料写 Approved 审核记录），取值 true 恢复人工审核；`GET/POST api/vehicle-audits|vehicle-certificates` 的 toggle 与 auto-approve-pending 端点（`VEHICLE_AUDIT`、开关开启 400、写审计）；后台审核管理页新增「审核开关」控制区（`SYSTEM_CONFIG_MANAGE`，集中切换司机/车辆四个开关）、车辆与车辆证件审核面板提示条与一键按钮、车主端提交后自动通过提示；新增集成测试 13 项（车辆资料 6、车辆证件 7）；无新迁移；定向集成 42/42、单元 134/134、`dotnet build` 0 错误 0 警告、`vue-tsc` 0 错误、`npm run build` 11.91s、OpenSpec 34/34 通过；全量集成 391/391（24m08s）通过；容器重建并完成端到端验证（75/75 项）。
- [x] **P1** 后台货源列表与文件管理独立页面（2027-01-01，`admin-freight-and-file-pages`）：后端 `GET /api/admin/freights`（`FREIGHT_AUDIT` 权限 + 失败审计，关键字/货源状态/审核状态筛选、白名单排序与分页，敏感字段不外泄，返回 `rowVersion`）与 `PUT /api/admin/freights/{freightId}/status`（`FREIGHT_AUDIT` + `PLATFORM_ADMIN` 双重校验，仅支持上架（含暂停恢复）与下架，写 `FREIGHT_STATUS_CHANGE`/`ACCESS_DENIED` 审计、`rowVersion` 并发冲突 409），`GET /api/rbac/me/permissions` 新增 `roleCodes`；前端 `/admin/freights` 货源列表页（末尾固定「查看」与「上架」/「恢复上架」/「下架」操作列、货源详情弹窗、不可操作与禁用提示）与 `/admin/files` 文件管理页（复用既有文件列表/下载/删除接口，分类/状态/上传人 ID 筛选、下载、二次确认逻辑删除），`AdminLayout` 菜单与 `AdminIndexView` 入口同步；新增集成测试 4 项；无新迁移、无新权限码；全量集成 398/398、单元 134/134、`vue-tsc` 0 错误、`npm run build` 成功、OpenSpec 35/35；容器重建并完成端到端验证（65/65 项）。
- [ ] 成交解除审核已由订单管理页承载（确认解除/拒绝解除/取消成交），是否另设独立页面待确认。
- [ ] compose 内置 SQL Server 服务、镜像仓库与 CI 流水线、HTTPS/TLS 终止（前端容器化与反向代理已完成）。
- [ ] **待确认** `Freights.WeightUnit`、`VolumeUnit`、`QuantityUnit` 字典取值（前端暂按常见约定：吨/千克、立方米/升、件/托/箱 展示）。
- [ ] 完成 OpenSpec 变更归档（`r3-1`、`db05`、`auth-profile-and-vehicle-audit`、`driver-profile-and-certificate`、`freight-publishing-and-audit`、`quotation-and-negotiation`、`deal-record-lifecycle`、`file-config-audit-service`、`rbac-permission-enforcement`、`frontend-web-application`、`local-docker-deployment`、`admin-management-frontend`、`admin-portal-separation`、`driver-reregistration`、`password-login`、`driver-certificate-driver-selection`、`admin-data-lists`、`admin-driver-detail`、`freight-publishing-adjust`、`vehicle-certificate-audit`、`admin-driver-certificate-audit`、`quotation-guidance-and-cert-auto-void`、`driver-audit-auto-approve-toggle`、`driver-certificate-audit-auto-approve-toggle`、`vehicle-audit-auto-approve-toggle`、`admin-freight-and-file-pages`；`admin-write-operations` 已于 2026-12-31 归档至 `changes/archive/2027-01-01-admin-write-operations/`）。
