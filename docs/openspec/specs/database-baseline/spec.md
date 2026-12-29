# 数据库结构基线规格

## Purpose

本规格定义城际物流平台 V1.0 一期 SQL Server 数据库结构基线。数据库版本为 R3.1，一期共 25 张表，数据库结构以 R3.1 SQL Server 建库脚本为准。

## Requirements

### Requirement: REQ-DB-001 数据库总体约定

数据库 MUST 使用 Microsoft SQL Server。主键 MUST 使用 BIGINT IDENTITY，时间 MUST 统一 UTC 且类型为 DATETIME2(3)，金额 MUST 使用 DECIMAL(18,2)，外键删除策略 MUST 为 NO ACTION，并发控制 MUST 使用 ROWVERSION，业务版本 MUST 使用 FreightVersion，历史表原则上只新增。

#### Scenario: 建库产物符合总体约定

- **WHEN** 在 SQL Server 上执行 R3.1 建库脚本
- **THEN** 生成的主键、金额与时间列类型符合上述约定
- **AND** 全部外键的删除策略为 NO ACTION

### Requirement: REQ-DB-002 数据库模块与表清单

一期数据库 MUST 包含且仅包含 25 张表：DB01 用户与身份认证（Users、UserIdentities、UserSessions）、DB03 角色权限（Roles、Permissions、UserRoles、RolePermissions）、DB04 司机管理（Drivers、DriverCertificates、DriverAuditRecords）、DB05 车辆管理（Vehicles、VehicleCertificates、DriverVehicles、VehicleAuditRecords）、DB06 货源管理（Freights、FreightTargets、FreightAttachments、FreightAuditRecords）、DB07 报价管理（Quotations、QuotationRecords）、DB08 撮合成交记录（FreightDeals、FreightDealRecords）、DB13 系统基础设施（FileRecords、SystemConfigurations、AuditLogs）。

#### Scenario: 模块归属正确

- **WHEN** 执行建库脚本并统计业务表
- **THEN** 业务表数量为 25
- **AND** 每张表归属既定的数据库模块

### Requirement: REQ-DB-003 明确不建设的模块

DB02 企业组织、DB09 运输管理、DB10 运输跟踪、DB11 签收与异常、DB12 消息中心 MUST NOT 在一期建表。

#### Scenario: 一期不建非范围表

- **WHEN** 执行 R3.1 建库脚本
- **THEN** 不产生上述模块的数据表
- **AND** 一期范围不因建表被扩大

### Requirement: REQ-DB-004 关系约束

UserIdentities、UserSessions、UserRoles、Drivers MUST 关联 Users，Vehicles MUST 通过 OwnerUserId 关联 Users。司机与车辆相关表 MUST 关联 Drivers 与 Vehicles。货源、报价、成交及基础设施相关表 MUST 按本文「关系矩阵」章节关联用户、货源、报价、车辆与文件记录。

具体外键、复合关系和列级约束 MUST 以 R3.1 SQL 文件为准。

#### Scenario: 关联关系完整

- **WHEN** 执行建库脚本并检查外键
- **THEN** 关系矩阵中的全部关系均建立为外键
- **AND** 复合关系按 R3.1 SQL 定义创建

### Requirement: REQ-DB-005 用户头像循环引用

Users.AvatarFileId 与 FileRecords.Id 之间存在循环引用。建库时 MUST 先完成基础表创建，再添加相关外键。

#### Scenario: 循环引用可建库

- **WHEN** 在空库执行建库脚本
- **THEN** 脚本不因 Users 与 FileRecords 的循环引用而失败
- **AND** 最终存在指向 FileRecords 的头像外键

### Requirement: REQ-DB-006 会话自关联

UserSessions.ReplacedBySessionId MUST 为自关联字段，外键删除采用 NO ACTION，替换关系 MUST 具备相应唯一性约束，具体过滤条件以 R3.1 SQL 为准。

#### Scenario: 会话替换关系唯一

- **GIVEN** 会话 A 已被会话 B 替换
- **WHEN** 再次出现指向 A 的替换记录
- **THEN** 唯一约束拦截重复
- **AND** 替换关系保持唯一

### Requirement: REQ-DB-007 当前证件唯一性

司机当前证件 MUST 使用 DriverId + CertificateType 的 IsCurrent=1 过滤唯一索引，车辆当前证件 MUST 使用 VehicleId + CertificateType 的 IsCurrent=1 过滤唯一索引。

#### Scenario: 当前证件唯一

- **GIVEN** 某司机某证件类型已有当前版本
- **WHEN** 再次写入同类型 IsCurrent=1 记录
- **THEN** 过滤唯一索引拦截重复
- **AND** 当前证件保持唯一

### Requirement: REQ-DB-008 车辆授权时间

同一司机同一车辆的有效授权时间区间 MUST NOT 重叠。普通唯一索引不能完整实现该约束，必须由应用事务和并发保护完成。

#### Scenario: 授权区间重叠由应用层拦截

- **GIVEN** 已存在一段有效授权
- **WHEN** 新授权区间与既有有效授权存在交集
- **THEN** 应用层在事务与锁保护下拒绝创建
- **AND** 不产生冲突的有效授权记录

### Requirement: REQ-DB-009 报价唯一性

同一司机对同一货源 MUST 只能有一份 IsActive=1 的报价，使用过滤唯一索引实现。

#### Scenario: 有效报价唯一

- **GIVEN** 某司机对某货源已有 IsActive=1 的报价
- **WHEN** 再次写入同组合的 IsActive=1 报价
- **THEN** 过滤唯一索引拦截重复
- **AND** 同一货源同一司机保持唯一有效报价

### Requirement: REQ-DB-010 成交唯一性

FreightDeals 的 FreightId MUST 唯一，QuotationId MUST 唯一，并 MUST 使用必要的复合关系保证成交记录中的货源、报价、司机、车辆和版本一致。

#### Scenario: 成交唯一与复合一致

- **GIVEN** 某货源已生成成交记录
- **WHEN** 再次为该货源创建成交
- **THEN** 唯一约束拦截重复
- **AND** 复合外键保证成交主体与所引用报价一致

### Requirement: REQ-DB-011 版本控制

ROWVERSION MUST 用于数据库行并发控制，FreightVersion MUST 用于货源业务版本控制，二者不能互相替代。货源版本变化时，MUST 按报价业务规则处理旧报价。

#### Scenario: 行版本与业务版本各自独立

- **WHEN** 同一行被并发更新且货源内容发生影响报价条件的变化
- **THEN** ROWVERSION 用于检测并发更新冲突
- **AND** FreightVersion 用于表达货源业务版本变化

### Requirement: REQ-DB-012 历史数据只新增

DriverAuditRecords、VehicleAuditRecords、FreightAuditRecords、QuotationRecords、FreightDealRecords、AuditLogs MUST 只新增，历史记录 MUST NOT 被普通业务覆盖。

#### Scenario: 历史记录不被覆盖

- **WHEN** 发生新的审核、议价或成交动作
- **THEN** 系统新增对应历史记录
- **AND** 既有历史记录内容保持不变

### Requirement: REQ-DB-013 结构变更要求

任何修改 R3.1 数据库结构的行为 MUST 提供修改原因、涉及表和字段、业务影响、兼容性分析、数据迁移方案、回滚方案和 OpenSpec 更新内容。不得未经确认修改一期数据库基线。

#### Scenario: 结构变更需完整说明

- **WHEN** 有人提出修改 R3.1 表结构
- **THEN** 必须给出上述全部说明材料
- **AND** 未经确认不修改基线

### Requirement: REQ-DB-014 验收与验证状态

验收 MUST 覆盖 25 张表完整存在、模块归属正确、主键和外键正确、过滤唯一索引正确、CHECK 约束正确、复合关系正确、删除策略正确、时间与金额类型符合规范、结构核验 SQL 能够执行，并 MUST 留存实际 SQL Server 执行结果的验证记录。

具体字段、长度、精度、默认值、索引定义和 CHECK 表达式 MUST 与 R3.1 SQL 原文件逐项核对后才能标记为已验证，不得仅根据本规格声明已完成 SQL Server 执行验证。

#### Scenario: 建库与核验结果可追溯

- **WHEN** 在隔离测试库执行 R3.1 建库脚本并执行建库后结构核验 SQL
- **THEN** 25 张表全部存在且核验项全部通过
- **AND** 执行时间、数据库版本与核验输出被记录为验证证据

## 关系矩阵

| 表 | 关联对象 |
| --- | --- |
| UserIdentities | Users |
| UserSessions | Users |
| UserRoles | Users |
| Drivers | Users |
| Vehicles | Users（OwnerUserId） |
| DriverCertificates | Drivers |
| DriverAuditRecords | Drivers |
| VehicleCertificates | Vehicles |
| VehicleAuditRecords | Vehicles |
| DriverVehicles | Drivers、Vehicles |
| Freights | Users |
| FreightTargets | Freights、Drivers |
| FreightAttachments | Freights、FileRecords |
| FreightAuditRecords | Freights |
| Quotations | Freights、Drivers、Vehicles |
| QuotationRecords | Quotations |
| FreightDeals | Freights、Quotations、Drivers、Vehicles、Users |
| FreightDealRecords | FreightDeals |
| FileRecords | 上传用户 |
| SystemConfigurations | 配置更新人 |
| AuditLogs | 操作者 |

## 验收标准

- 25 张表完整存在。
- 模块归属正确。
- 主键和外键正确。
- 过滤唯一索引正确。
- CHECK 约束正确。
- 复合关系正确。
- 删除策略正确。
- 时间和金额类型符合规范。
- 结构核验 SQL 能够执行。
- 实际 SQL Server 执行结果必须留存验证记录。
