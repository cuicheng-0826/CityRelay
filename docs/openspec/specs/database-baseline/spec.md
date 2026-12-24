# 数据库结构基线规格

## 1. 概述

本规格定义城际物流平台 V1.0 一期 SQL Server 数据库结构基线。

数据库版本：R3.1。

一期数据库共 25 张表。

数据库结构以 R3.1 SQL Server 建库脚本为准。

## 2. 数据库总体约定

- 数据库：Microsoft SQL Server。
- 主键：BIGINT IDENTITY。
- 时间：UTC。
- 时间类型：DATETIME2(3)。
- 金额：DECIMAL(18,2)。
- 外键删除策略：NO ACTION。
- 并发控制：ROWVERSION。
- 业务版本：FreightVersion。
- 历史表原则上只新增。

## 3. 数据库模块

### DB01 用户与身份认证

3 张表：

1. Users
2. UserIdentities
3. UserSessions

### DB03 角色权限

4 张表：

1. Roles
2. Permissions
3. UserRoles
4. RolePermissions

### DB04 司机管理

3 张表：

1. Drivers
2. DriverCertificates
3. DriverAuditRecords

### DB05 车辆管理

4 张表：

1. Vehicles
2. VehicleCertificates
3. DriverVehicles
4. VehicleAuditRecords

### DB06 货源管理

4 张表：

1. Freights
2. FreightTargets
3. FreightAttachments
4. FreightAuditRecords

### DB07 报价管理

2 张表：

1. Quotations
2. QuotationRecords

### DB08 撮合成交记录

2 张表：

1. FreightDeals
2. FreightDealRecords

### DB13 系统基础设施

3 张表：

1. FileRecords
2. SystemConfigurations
3. AuditLogs

## 4. 明确不建设的模块

以下模块一期不建表：

- DB02 企业组织。
- DB09 运输管理。
- DB10 运输跟踪。
- DB11 签收与异常。
- DB12 消息中心。

## 5. 关系约束

### 5.1 用户关系

- UserIdentities 关联 Users。
- UserSessions 关联 Users。
- UserRoles 关联 Users。
- Drivers 关联 Users。
- Vehicles 通过 OwnerUserId 关联 Users。

### 5.2 司机车辆关系

- DriverCertificates 关联 Drivers。
- DriverAuditRecords 关联 Drivers。
- VehicleCertificates 关联 Vehicles。
- DriverVehicles 关联 Drivers 和 Vehicles。
- VehicleAuditRecords 关联 Vehicles。

### 5.3 货源关系

- Freights 关联 Users。
- FreightTargets 关联 Freights 和 Drivers。
- FreightAttachments 关联 Freights 和 FileRecords。
- FreightAuditRecords 关联 Freights。

### 5.4 报价关系

- Quotations 关联 Freights、Drivers 和 Vehicles。
- QuotationRecords 关联 Quotations。
- FreightDeals 关联 Freights、Quotations、Drivers、Vehicles 和 Users。
- FreightDealRecords 关联 FreightDeals。

### 5.5 基础设施关系

- FileRecords 关联上传用户。
- SystemConfigurations 关联配置更新人。
- AuditLogs 关联操作者。

具体外键、复合关系和列级约束必须以 R3.1 SQL 文件为准。

## 6. 特殊数据库设计

### 6.1 用户头像循环引用

Users.AvatarFileId 与 FileRecords.Id 之间存在关联。

创建表时应先完成基础表创建，再添加相关外键。

### 6.2 会话自关联

UserSessions.ReplacedBySessionId 为自关联字段。

外键删除采用 NO ACTION。

替换关系需要相应唯一性约束，具体过滤条件以 R3.1 SQL 为准。

### 6.3 当前证件唯一性

司机当前证件：

DriverId + CertificateType。

车辆当前证件：

VehicleId + CertificateType。

使用 IsCurrent=1 的过滤唯一索引。

### 6.4 车辆授权时间

同一司机同一车辆的有效授权时间区间不能重叠。

普通唯一索引不能完整实现该约束。

必须由应用事务和并发保护完成。

### 6.5 报价唯一性

同一司机对同一货源只能有一份 IsActive=1 的报价。

使用过滤唯一索引。

### 6.6 成交唯一性

FreightDeals：

- FreightId 唯一。
- QuotationId 唯一。

必要的复合关系用于保证成交记录中的货源、报价、司机、车辆和版本一致。

## 7. 版本控制

ROWVERSION 用于数据库行并发控制。

FreightVersion 用于货源业务版本控制。

二者不能互相替代。

货源版本变化时，必须按报价业务规则处理旧报价。

## 8. 历史数据

以下记录原则上只新增：

- DriverAuditRecords。
- VehicleAuditRecords。
- FreightAuditRecords。
- QuotationRecords。
- FreightDealRecords。
- AuditLogs。

历史记录不得被普通业务覆盖。

## 9. 结构变更要求

任何修改 R3.1 数据库结构的行为必须提供：

- 修改原因。
- 涉及表和字段。
- 业务影响。
- 兼容性分析。
- 数据迁移方案。
- 回滚方案。
- OpenSpec 更新内容。

不得未经确认修改一期数据库基线。

## 10. 验收要求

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

## 11. 验证状态说明

本规格依据已有 R3.1 设计记录整理。

具体字段、长度、精度、默认值、索引定义和 CHECK 表达式，必须与 R3.1 SQL 原文件逐项核对后才能标记为已验证。

不得仅根据本规格声明已经完成 SQL Server 执行验证。