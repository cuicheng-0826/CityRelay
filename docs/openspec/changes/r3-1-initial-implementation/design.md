# 城际物流平台 V1.0 初始实施技术设计

## 1. 设计目标

本设计用于指导城际物流平台 V1.0 的初始开发实施。

核心目标：

1. 建立清晰、可维护的前后端分离架构。
2. 保证业务模块之间的依赖关系明确。
3. 保证数据库结构与业务规则一致。
4. 保证报价、议价和成交等核心流程具备事务一致性。
5. 保证个人用户之间的业务数据隔离。
6. 对身份凭证、证件、联系方式和文件访问实施必要保护。
7. 避免在一期引入不必要的复杂架构和非一期业务。

## 2. 总体技术架构

### 2.1 后端技术栈

| 技术 | 选型 |
|---|---|
| 开发语言 | C# |
| 运行平台 | .NET 10 |
| Web 框架 | ASP.NET Core Web API |
| ORM | Entity Framework Core |
| 数据库 | SQL Server |
| 身份认证 | JWT |
| Token 管理 | Refresh Token |
| 接口文档 | OpenAPI |
| 日志 | Microsoft.Extensions.Logging 及结构化日志方案 |
| 测试 | xUnit |
| 数据库迁移 | EF Core Migrations |

### 2.2 前端技术栈

| 技术 | 选型 |
|---|---|
| 核心框架 | Vue 3 |
| 开发语言 | TypeScript |
| 构建工具 | Vite |
| UI 组件库 | Element Plus |
| 状态管理 | Pinia |
| 路由 | Vue Router |
| HTTP 请求 | Axios |
| 测试 | Vitest |

### 2.3 数据库

- 数据库：Microsoft SQL Server。
- 主键：BIGINT IDENTITY。
- 时间字段：DATETIME2(3)。
- 统一使用 UTC 时间。
- 金额字段：DECIMAL(18,2)。
- 业务版本：INT。
- 并发控制：ROWVERSION。
- 业务外键默认使用 NO ACTION。
- 数据库对象统一使用 dbo Schema。

### 2.4 架构模式

采用前后端分离的模块化单体架构。

一期不采用微服务，不引入分布式事务，不拆分多个业务数据库。

业务模块在同一个后端应用中独立组织，通过明确的应用服务和领域规则协作。

## 3. 后端项目结构

建议目录：

```text
src/
├── Logistics.Api/
│   ├── Controllers/
│   ├── Middleware/
│   ├── Filters/
│   ├── Extensions/
│   └── Program.cs
│
├── Logistics.Application/
│   ├── Common/
│   ├── Accounts/
│   ├── Permissions/
│   ├── Drivers/
│   ├── Vehicles/
│   ├── Freights/
│   ├── Quotations/
│   ├── Deals/
│   ├── Files/
│   └── Auditing/
│
├── Logistics.Domain/
│   ├── Common/
│   ├── Accounts/
│   ├── Permissions/
│   ├── Drivers/
│   ├── Vehicles/
│   ├── Freights/
│   ├── Quotations/
│   └── Deals/
│
└── Logistics.Infrastructure/
    ├── Persistence/
    │   ├── LogisticsDbContext.cs
    │   ├── Configurations/
    │   └── Migrations/
    ├── Authentication/
    ├── Cryptography/
    ├── FileStorage/
    ├── Logging/
    └── Services/

tests/
├── Logistics.UnitTests/
├── Logistics.IntegrationTests/
└── Logistics.ArchitectureTests/
```

### 3.1 各层职责

**API 层**

- 接收 HTTP 请求。
- 进行模型绑定和基础参数验证。
- 调用 Application 层。
- 统一返回 API 响应。
- 处理认证、授权和异常中间件。

API 层不直接编写复杂业务规则，也不直接操作 DbContext 完成业务流程。

**Application 层**

- 实现应用用例。
- 组织业务流程。
- 执行权限和业务资格校验。
- 控制数据库事务。
- 调用 Domain 和 Infrastructure 提供的能力。

**Domain 层**

- 保存核心业务实体和业务规则。
- 定义状态转换规则。
- 定义金额、版本、资格等业务约束。
- 不依赖 ASP.NET Core 和 EF Core。

**Infrastructure 层**

- 实现 EF Core 数据持久化。
- 实现 Token、加密和文件存储。
- 实现日志、外部基础设施接口。
- 提供数据库迁移。

## 4. 业务模块设计

### 4.1 用户与身份认证模块

涉及数据表：

- Users
- UserIdentities
- UserSessions

核心服务：

- UserRegistrationService
- AuthenticationService
- TokenService
- RefreshTokenService

关键规则：

1. 一个个人用户可以同时具有货主和司机业务身份。
2. 用户账户身份与后台管理角色分离。
3. 用户登录身份凭证独立管理。
4. Refresh Token 数据库中只保存 Hash。
5. Refresh Token 轮换时，旧 Session 必须被撤销或标记为已替换。
6. 发现已使用 Token 重放时，应按安全策略撤销相关会话。
7. 用户禁用后，不允许继续进行受保护的业务操作。

### 4.2 后台角色与权限模块

涉及数据表：

- Roles
- Permissions
- UserRoles
- RolePermissions

核心服务：

- RoleService
- PermissionService
- AuthorizationService

关键规则：

1. 后台角色用于平台管理人员。
2. 货主和司机不通过后台角色表表达业务身份。
3. 角色和权限关联只维护当前有效关系。
4. 资源所有权由具体业务模块判断。
5. 禁用角色或权限后，相关权限不能继续生效。

### 4.3 司机管理模块

涉及数据表：

- Drivers
- DriverCertificates
- DriverAuditRecords

核心服务：

- DriverService
- DriverCertificateService
- DriverAuditService
- DriverEligibilityService

关键规则：

1. 一个用户最多对应一条司机资料。
2. 司机证件换发采用新增版本方式。
3. 只有审核通过的证件才能作为当前有效证件。
4. 司机审核记录只新增，不覆盖历史记录。
5. 司机报价资格需要综合判断账户、司机状态、审核状态和必要证件。

### 4.4 车辆管理模块

涉及数据表：

- Vehicles
- VehicleCertificates
- DriverVehicles
- VehicleAuditRecords

核心服务：

- VehicleService
- VehicleCertificateService
- DriverVehicleAuthorizationService
- VehicleEligibilityService

关键规则：

1. 车辆必须归属于一个个人用户。
2. 司机使用非本人车辆时，必须具有有效授权。
3. 本人使用关系必须满足司机用户与车辆所有人一致。
4. 他人授权必须由车主确认。
5. 授权有效区间采用半开区间 `[StartAt, EndAt)`。
6. 同一司机与同一车辆的有效授权时间段不能重叠。
7. 车辆禁用、注销或授权撤销后，不允许用于新的报价。
8. 已有报价和成交中的车辆信息快照不因车辆资料变化而改写。

授权区间重叠不能仅依靠普通唯一索引解决，应由应用事务、锁定策略和必要的并发保护实现。

### 4.5 货源管理模块

涉及数据表：

- Freights
- FreightTargets
- FreightAttachments
- FreightAuditRecords

核心服务：

- FreightService
- FreightPublicationService
- FreightVisibilityService
- FreightAuditService
- FreightExpirationService

关键规则：

1. 货源发布人必须是个人用户。
2. 货源必须经过规定的审核流程后才能进入招募中状态。
3. 货源可见性分为公开、指定司机、公开并指定司机优先。
4. 司机只能查看符合可见性规则的货源。
5. 指定司机名单只能由货主本人维护。
6. 货源重要条件修改必须递增 FreightVersion。
7. 货源版本变化时，旧版本未完成报价必须按规则失效。
8. 货源进入成交状态后，不允许修改影响成交条件的字段。
9. 货源附件必须通过货源访问权限进行授权。

货源版本变化、旧报价失效及报价历史新增必须在同一数据库事务内完成。

### 4.6 报价与议价模块

涉及数据表：

- Quotations
- QuotationRecords

核心服务：

- QuotationService
- QuotationNegotiationService
- QuotationEligibilityService
- QuotationExpirationService

关键规则：

1. 司机必须具备有效司机身份。
2. 司机必须具备有效车辆使用关系。
3. 车辆必须处于允许报价的状态。
4. 司机和车辆必须满足货源要求。
5. 报价必须绑定当前 FreightVersion。
6. 固定价格货源的报价金额必须符合固定价格规则。
7. 报价金额必须大于零。
8. 报价币种必须与货源币种一致。
9. 同一司机对同一货源只能存在一份占用待处理名额的报价。
10. 报价状态变化必须同步写入 QuotationRecords。
11. 报价历史只新增，不修改和删除。

`IsActive` 仅表示报价是否占用待处理报价名额，不代表历史报价是否仍具有业务意义。

报价主表与历史表必须在同一事务中更新。

### 4.7 撮合成交模块

涉及数据表：

- FreightDeals
- FreightDealRecords

核心服务：

- FreightDealService
- FreightDealClosureService

关键规则：

1. 只有货主本人可以接受该货源的报价。
2. 只有当前有效版本的报价可以被接受。
3. 接受报价前必须重新检查司机、车辆和授权资格。
4. 成交金额必须等于最终报价金额。
5. 成交币种必须与货源币种一致。
6. 同一货源最多生成一条成交记录。
7. 同一报价最多生成一条成交记录。
8. 成交记录保存必要的货源、司机、车辆和金额快照。
9. 成交记录及其操作历史只新增，不因原始资料变化而改写。
10. 成交解除不自动重新开放货源。

成交记录是信息撮合结果，不是运输订单。

## 5. 核心业务事务设计

### 5.1 接受报价与生成成交记录

这是整个系统最重要的事务流程。

必须保证以下操作整体成功或整体回滚：

1. 验证当前操作用户为货源发布人。
2. 锁定并读取货源记录。
3. 验证货源处于允许成交的状态。
4. 验证报价属于当前货源。
5. 验证报价 FreightVersion 与货源 FreightVersion 一致。
6. 验证报价状态允许接受。
7. 验证报价对应的司机、车辆和授权关系仍然有效。
8. 验证货源和报价币种一致。
9. 更新报价状态为已接受的事务中间状态。
10. 写入报价接受历史。
11. 创建 FreightDeals 成交记录。
12. 写入成交创建历史。
13. 将最终报价状态更新为已成交。
14. 将其他未完成报价设置为失效。
15. 将货源状态更新为成交。
16. 写入必要的审计记录。
17. 提交事务。

推荐在 Application 层通过一个统一的成交应用服务执行整个事务。

事务隔离与锁定方式必须经过 SQL Server 集成测试验证，不能只依赖应用层先查询、后更新的普通流程。

### 5.2 货源版本更新事务

当货主修改影响司机决策的货源条件时：

1. 校验货主身份和货源归属。
2. 校验货源状态允许修改。
3. 锁定或使用乐观并发机制读取货源。
4. 更新货源业务字段。
5. FreightVersion 增加 1。
6. 将旧版本未完成报价设置为失效。
7. 为相关报价新增失效历史。
8. 写入必要审计日志。
9. 提交事务。

FreightVersion 是业务版本号，ROWVERSION 是数据库并发控制标记，两者不能互相替代。

### 5.3 报价历史序号并发控制

QuotationRecords.SequenceNumber 必须在并发场景下保持唯一和连续性要求所定义的顺序。

禁止使用没有锁保护的：

```sql
SELECT MAX(SequenceNumber) + 1
```

推荐在事务内锁定对应 Quotations 主记录，再生成下一序号并插入历史。

### 5.4 成交解除事务

成交解除申请、审核和最终关闭必须使用事务保护。

- 申请解除：更新当前申请字段并新增历史。
- 拒绝解除：恢复成交有效状态，清空当前申请字段，并新增拒绝历史。
- 同意解除：更新成交状态及关闭信息，并新增关闭历史。
- 解除完成后不自动将货源恢复为招募中。

## 6. 数据库实施设计

### 6.1 数据库基线

以已经确认的 25 张表 R3.1 设计为开发基线。

模块分布：

| 模块 | 表数量 |
|---|---:|
| DB01 用户与身份认证 | 3 |
| DB03 角色权限 | 4 |
| DB04 司机管理 | 3 |
| DB05 车辆管理 | 4 |
| DB06 货源管理 | 4 |
| DB07 报价管理 | 2 |
| DB08 撮合成交记录 | 2 |
| DB13 系统基础设施 | 3 |
| 合计 | 25 |

DB02、DB09、DB10、DB11、DB12 不属于一期数据库建设范围。

### 6.2 EF Core 实施原则

1. 使用一个主 DbContext。
2. 每张表建立对应 Entity。
3. 使用 IEntityTypeConfiguration 配置实体映射。
4. 不依赖 EF Core 默认约定推导重要数据库约束。
5. 主键、外键、唯一索引、过滤索引、CHECK 约束显式配置。
6. 对 ROWVERSION 字段配置并发令牌。
7. 统一配置 UTC 时间字段。
8. 数据库结构变化通过 Migration 管理。
9. Migration 需要经过 SQL Server 实例验证。
10. 不允许未经评审直接修改已发布的数据库基线。

### 6.3 关键数据库约束

必须落实：

- Users 与 UserIdentities 的身份唯一性。
- UserSessions 的 Token Hash 唯一性及替换关系约束。
- Drivers.UserId 唯一。
- Vehicles 当前有效车牌唯一。
- 当前有效司机证件版本唯一。
- 当前有效车辆证件版本唯一。
- FreightTargets 的货源与指定司机组合唯一。
- FreightAttachments 的货源与文件组合唯一。
- Quotations 的有效报价组合唯一。
- QuotationRecords 的报价与序号组合唯一。
- FreightDeals.FreightId 唯一。
- FreightDeals.QuotationId 唯一。
- FreightDealRecords 的成交记录与序号组合唯一。
- FileRecords 存储定位唯一性。

所有业务外键默认使用 NO ACTION，避免级联删除业务历史。

跨表状态约束、授权时间区间不重叠、成交数据一致性等，不能假设普通 CHECK 约束就能完整解决，必须在业务事务中实施并测试。

## 7. API 设计原则

### 7.1 统一规范

- 使用 REST 风格资源路由。
- 使用 DTO 作为请求和响应模型。
- 不直接向前端返回 EF Core Entity。
- 统一异常处理。
- 统一分页参数。
- 统一时间格式。
- 统一业务错误码。
- 对需要认证的接口默认启用身份认证。
- 对需要管理权限的接口实施后台权限校验。
- 对货源、报价、成交等资源执行归属校验。

### 7.2 核心接口分组

```text
/api/v1/auth
/api/v1/users
/api/v1/roles
/api/v1/permissions
/api/v1/drivers
/api/v1/driver-certificates
/api/v1/vehicles
/api/v1/vehicle-certificates
/api/v1/driver-vehicles
/api/v1/freights
/api/v1/freight-targets
/api/v1/freight-attachments
/api/v1/quotations
/api/v1/quotation-records
/api/v1/freight-deals
/api/v1/files
/api/v1/system-configurations
/api/v1/audit-logs
```

具体接口方法、参数和响应结构在对应 capability 的规格和后续 API 设计文档中定义。

## 8. 前端设计原则

### 8.1 页面模块

- 账户注册和登录。
- 个人资料。
- 司机资料和证件。
- 车辆资料和证件。
- 货源发布和管理。
- 货源浏览和详情。
- 报价提交和报价管理。
- 报价议价。
- 成交记录。
- 后台审核。
- 后台角色权限。
- 文件管理和必要的系统配置。

### 8.2 前端安全原则

1. 前端路由权限只用于交互和页面访问控制。
2. 后端必须重新校验所有接口权限。
3. 不将敏感业务判断仅放在前端。
4. 不在浏览器长期保存明文 Refresh Token。
5. 根据最终部署方案确定 Token 存储和 Cookie 安全策略。
6. 文件访问必须由后端授权，不能直接暴露永久公开存储地址。

## 9. 安全与敏感数据处理

### 9.1 敏感数据

需要重点保护：

- 手机号码。
- 身份证号码。
- 驾驶证号码。
- 车辆相关证件号码。
- 装卸货详细地址。
- 装卸货联系人信息。
- 文件访问凭证。
- Refresh Token。

### 9.2 处理规则

1. 需要恢复展示的敏感字段采用加密存储。
2. 需要精确查重的字段采用带密钥 HMAC 摘要。
3. 不使用普通无密钥 Hash 代替敏感字段查重摘要。
4. Token 只保存不可逆 Hash。
5. 日志禁止记录密码、Token 和敏感数据明文。
6. 文件默认私有存储。
7. 文件访问必须经过业务权限验证。
8. 密钥和连接字符串通过安全配置管理，不写入 SystemConfigurations。

## 10. 文件存储设计

文件分为数据库元数据和文件本体两部分。

数据库：

- FileRecords 保存文件元数据。
- FreightAttachments 保存货源与文件关系。
- DriverCertificates 和 VehicleCertificates 保存证件与文件关联。

文件本体：

- 初期可采用本地私有存储。
- 存储服务通过统一接口封装。
- 后续可替换对象存储实现。
- 数据库只保存内部存储定位。
- 不允许客户端自行指定实际存储路径。
- 上传时校验文件实际类型、大小和内容。
- 下载时校验用户是否具有相应业务访问权限。

## 11. 并发控制设计

### 11.1 ROWVERSION

以下高并发业务实体应使用 ROWVERSION：

- Users（如基线配置）
- Drivers
- Vehicles
- Freights
- Quotations
- FreightDeals
- FileRecords
- SystemConfigurations

具体以最终数据库基线为准。

ROWVERSION 用于检测并发更新，不作为业务版本号。

### 11.2 关键并发场景

必须测试：

1. 两个司机同时提交同一货源报价。
2. 司机重复提交报价。
3. 货主同时接受两份不同报价。
4. 货主接受报价时，货源被另一请求修改。
5. 报价提交时，车辆授权被撤销。
6. 两个请求同时修改同一报价金额。
7. 两个请求同时生成报价历史序号。
8. 两个请求同时申请解除成交。

必须通过数据库约束、事务、行锁或乐观并发控制共同保证数据正确性。

## 12. 审计与日志设计

### 12.1 AuditLogs

记录重要操作：

- 用户身份认证相关操作。
- 后台审核操作。
- 司机和车辆状态变更。
- 货源发布、审核和状态变更。
- 报价和议价关键操作。
- 成交创建和解除。
- 系统配置修改。
- 文件关键操作。

### 12.2 日志规则

- 审计日志与业务操作应在需要强一致性的场景中同事务写入。
- 技术运行日志与业务审计日志分离。
- 不记录密码、Token 和敏感数据明文。
- 系统操作允许 ActorUserId 为空，但必须明确 ActorType。
- 普通业务流程不允许修改或删除历史审计记录。

## 13. 测试设计

### 13.1 单元测试

覆盖：

- 业务状态转换。
- 司机报价资格。
- 车辆使用授权判断。
- 货源可见性规则。
- 报价金额规则。
- 货源版本规则。
- 成交状态规则。
- 权限判断。

### 13.2 集成测试

覆盖：

- EF Core 映射。
- SQL Server Migration。
- 唯一索引。
- 过滤索引。
- 外键。
- CHECK 约束。
- ROWVERSION。
- 事务回滚。
- 敏感字段加密和解密。

核心数据库测试必须使用真实 SQL Server 或与目标 SQL Server 行为足够一致的测试环境。不能仅使用 EF Core InMemory Provider 验证 SQL Server 的索引、事务和并发行为。

### 13.3 业务流程测试

必须覆盖：

1. 用户注册和登录。
2. 司机资料提交和审核。
3. 车辆资料提交和审核。
4. 司机车辆授权。
5. 货主发布货源。
6. 货源审核。
7. 司机浏览货源。
8. 司机提交报价。
9. 双方议价。
10. 货主接受报价。
11. 成交记录生成。
12. 其他报价失效。
13. 成交解除申请和处理。

### 13.4 安全测试

覆盖：

- 未登录访问。
- 无权限访问。
- 跨用户访问货源。
- 跨用户查看报价。
- 非货主接受报价。
- 非司机修改报价。
- 未授权车辆报价。
- 私有文件越权访问。
- Refresh Token 重放。
- 敏感数据泄漏。

## 14. 实施顺序

按照 `tasks.md` 的阶段推进：

1. 项目环境和数据库基线核验。
2. EF Core 数据层建设。
3. 数据库 Migration。
4. 用户与身份认证。
5. 后台角色与权限。
6. 司机管理。
7. 车辆管理。
8. 货源管理。
9. 报价与议价。
10. 撮合成交记录。
11. 文件管理。
12. 系统配置与审计。
13. 前端业务页面。
14. 测试与质量验证。
15. 部署与交付。

阶段之间可以进行必要的并行开发，但不得跳过数据库基线、身份认证、业务权限和核心事务设计。

## 15. 已知风险与待验证事项

以下事项不能仅凭当前设计文档认定已经解决：

1. SQL Server R3.1 完整建库脚本尚未在真实 SQL Server 实例执行验证。
2. EF Core Migration 与 R3.1 DDL 的一致性尚待验证。
3. DriverVehicles 授权时间区间不重叠需要实际并发测试。
4. 报价接受与成交生成需要进行真实数据库事务测试。
5. FreightDeals 与 Quotations 的复合关系约束需要验证实际 SQL Server 建表及插入行为。
6. 文件存储的部署路径、备份和恢复策略需要结合部署环境确定。
7. JWT 密钥管理和 Refresh Token 存储策略需要在部署阶段落实。
8. 证件审核规则需要按照实际适用的业务要求配置，不能仅依赖固定的证件类型枚举。
9. 报价状态流转和议价双方操作的边界需要通过自动化测试验证。

## 16. 设计决策总结

| 决策项 | 最终方案 |
|---|---|
| 项目架构 | 前后端分离 |
| 后端架构 | 模块化单体 |
| 后端框架 | ASP.NET Core Web API |
| 前端框架 | Vue 3 |
| 数据库 | SQL Server |
| ORM | EF Core |
| 数据库上下文 | 初期一个主 DbContext |
| 认证方式 | JWT + Refresh Token |
| 用户类型 | 个人用户 |
| 业务身份 | 货主、司机 |
| 后台权限 | 角色与权限 |
| 数据库表数量 | 25 张 |
| 主键 | BIGINT IDENTITY |
| 时间标准 | UTC |
| 并发控制 | ROWVERSION + 数据库事务 |
| 业务版本 | FreightVersion |
| 文件存储 | 私有存储 + 数据库元数据 |
| 服务架构 | 不采用微服务 |
| 一期业务终点 | 达成撮合并生成成交记录 |
| 运输履约 | 不属于一期范围 |

本设计是 V1.0 初始实施的技术指导文件。实际开发中如需修改核心架构、数据库基线或一期业务边界，应先更新对应 OpenSpec 规格和变更文档，再实施代码修改。