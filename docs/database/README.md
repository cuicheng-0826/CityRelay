# 城际物流平台 V1.0 — 25 张表单表设计文档

本目录按数据库模块拆分，包含 25 张保留表的独立设计文档。DB02、DB09–DB12 一期不建表，不生成单表设计。

## 文档状态与使用说明
- 本包基于当前第三轮结构化设计基线及可恢复的第二轮字段基线整理。
- 这是一套逐表设计文档，不是最终冻结版 SQL DDL，也不代表已执行 SQL Server / EF Core 验证。
- 对于第三轮复核已明确的规则，按第三轮规则表述；字段层面若仍有待最终冻结事项，应在 DDL 生成前统一确认。
- `UpdatedAt` 由应用层维护；时间统一 UTC / `DATETIME2(3)`；FK 默认 `NO ACTION`；历史表只新增。

## 模块目录

- [DB01/Users.md](DB01/Users.md) — 个人用户主表
- [DB01/UserIdentities.md](DB01/UserIdentities.md) — 用户登录身份凭证表
- [DB01/UserSessions.md](DB01/UserSessions.md) — 用户刷新令牌会话表
- [DB03/Roles.md](DB03/Roles.md) — 后台角色表
- [DB03/Permissions.md](DB03/Permissions.md) — 后台权限定义表
- [DB03/UserRoles.md](DB03/UserRoles.md) — 用户角色关联表
- [DB03/RolePermissions.md](DB03/RolePermissions.md) — 角色权限关联表
- [DB04/Drivers.md](DB04/Drivers.md) — 司机档案表
- [DB04/DriverCertificates.md](DB04/DriverCertificates.md) — 司机证件表
- [DB04/DriverAuditRecords.md](DB04/DriverAuditRecords.md) — 司机审核历史表
- [DB05/Vehicles.md](DB05/Vehicles.md) — 车辆主表
- [DB05/VehicleCertificates.md](DB05/VehicleCertificates.md) — 车辆证件表
- [DB05/DriverVehicles.md](DB05/DriverVehicles.md) — 司机车辆授权关系表
- [DB05/VehicleAuditRecords.md](DB05/VehicleAuditRecords.md) — 车辆审核历史表
- [DB06/Freights.md](DB06/Freights.md) — 货源主表
- [DB06/FreightTargets.md](DB06/FreightTargets.md) — 货源指定司机表
- [DB06/FreightAttachments.md](DB06/FreightAttachments.md) — 货源附件关联表
- [DB06/FreightAuditRecords.md](DB06/FreightAuditRecords.md) — 货源审核历史表
- [DB07/Quotations.md](DB07/Quotations.md) — 司机报价主表
- [DB07/QuotationRecords.md](DB07/QuotationRecords.md) — 报价操作历史表
- [DB08/FreightDeals.md](DB08/FreightDeals.md) — 撮合成交主表
- [DB08/FreightDealRecords.md](DB08/FreightDealRecords.md) — 成交操作历史表
- [DB13/FileRecords.md](DB13/FileRecords.md) — 文件元数据表
- [DB13/SystemConfigurations.md](DB13/SystemConfigurations.md) — 系统配置表
- [DB13/AuditLogs.md](DB13/AuditLogs.md) — 系统审计日志表

## 模块统计

| 模块 | 表数 | 表名 |
|---|---:|---|
| DB01 | 3 | Users, UserIdentities, UserSessions |
| DB03 | 4 | Roles, Permissions, UserRoles, RolePermissions |
| DB04 | 3 | Drivers, DriverCertificates, DriverAuditRecords |
| DB05 | 4 | Vehicles, VehicleCertificates, DriverVehicles, VehicleAuditRecords |
| DB06 | 4 | Freights, FreightTargets, FreightAttachments, FreightAuditRecords |
| DB07 | 2 | Quotations, QuotationRecords |
| DB08 | 2 | FreightDeals, FreightDealRecords |
| DB13 | 3 | FileRecords, SystemConfigurations, AuditLogs |
| **合计** | **25** | |

## 重要边界

- 一期只实现个人货主与个人司机之间的货运信息撮合。
- 成交记录只证明撮合达成，不是运输订单，不纳入运输履约。
- 不建设企业组织、运输管理、运输跟踪、GPS、签收、异常、消息中心或即时聊天。
- 不把后续可能扩展的复杂业务字段提前加入当前 25 张表。
