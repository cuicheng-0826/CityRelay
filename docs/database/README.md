# 城际物流平台 V1.0 — 25 张表单表设计文档

本目录按数据库模块拆分，包含 25 张保留表的独立设计文档。DB02、DB09–DB12 一期不建表，不生成单表设计。

## 文档状态与使用说明
- 本包基于当前第三轮结构化设计基线及可恢复的第二轮字段基线整理。
- 这是一套逐表设计文档，不是最终冻结版 SQL DDL；除已明确标注为已验证的部分外，不代表已完成真实数据库 / EF Core 验证。
- 对于第三轮复核已明确的规则，按第三轮规则表述；字段层面若仍有待最终冻结事项，应在 DDL 生成前统一确认。
- `UpdatedAt` 由应用层维护；时间统一 UTC / `DATETIME2(3)`；FK 默认 `NO ACTION`；历史表只新增。
- R3.1 建库脚本已于 2026-12-29 在 SQL Server 2025 实际执行通过，核验结论与差异清单见 [06-R3.1建库核验与差异报告.md](06-R3.1建库核验与差异报告.md)。

## 总体设计文档

- [01-数据库总体设计.md](01-数据库总体设计.md)：数据库总体设计原则。
- [02-数据表字典.md](02-数据表字典.md)：全表字段字典。
- [03-关系索引与约束.md](03-关系索引与约束.md)：关系、索引与约束定义。
- [04-事务并发与状态规则.md](04-事务并发与状态规则.md)：事务、并发与状态机规则。
- [05-待统一复核事项.md](05-待统一复核事项.md)：冻结前待复核与差异清单。
- [06-R3.1建库核验与差异报告.md](06-R3.1建库核验与差异报告.md)：建库执行与结构核验结果、脚本缺陷修复、EF Core 模型与基线差异清单。
- [sql/](sql/README.md)：R3.1 建库脚本与建库后结构核验 SQL。

## 模块目录

- [DB01/Users.md](tables/DB01_用户与身份认证/01_Users.md) — 个人用户主表
- [DB01/UserIdentities.md](tables/DB01_用户与身份认证/02_UserIdentities.md) — 用户登录身份凭证表
- [DB01/UserSessions.md](tables/DB01_用户与身份认证/03_UserSessions.md) — 用户刷新令牌会话表
- [DB03/Roles.md](tables/DB03_角色权限/04_Roles.md) — 后台角色表
- [DB03/Permissions.md](tables/DB03_角色权限/05_Permissions.md) — 后台权限定义表
- [DB03/UserRoles.md](tables/DB03_角色权限/06_UserRoles.md) — 用户角色关联表
- [DB03/RolePermissions.md](tables/DB03_角色权限/07_RolePermissions.md) — 角色权限关联表
- [DB04/Drivers.md](tables/DB04_司机管理/08_Drivers.md) — 司机档案表
- [DB04/DriverCertificates.md](tables/DB04_司机管理/09_DriverCertificates.md) — 司机证件表
- [DB04/DriverAuditRecords.md](tables/DB04_司机管理/10_DriverAuditRecords.md) — 司机审核历史表
- [DB05/Vehicles.md](tables/DB05_车辆管理/11_Vehicles.md) — 车辆主表
- [DB05/VehicleCertificates.md](tables/DB05_车辆管理/12_VehicleCertificates.md) — 车辆证件表
- [DB05/DriverVehicles.md](tables/DB05_车辆管理/13_DriverVehicles.md) — 司机车辆授权关系表
- [DB05/VehicleAuditRecords.md](tables/DB05_车辆管理/14_VehicleAuditRecords.md) — 车辆审核历史表
- [DB06/Freights.md](tables/DB06_货源管理/15_Freights.md) — 货源主表
- [DB06/FreightTargets.md](tables/DB06_货源管理/16_FreightTargets.md) — 货源指定司机表
- [DB06/FreightAttachments.md](tables/DB06_货源管理/17_FreightAttachments.md) — 货源附件关联表
- [DB06/FreightAuditRecords.md](tables/DB06_货源管理/18_FreightAuditRecords.md) — 货源审核历史表
- [DB07/Quotations.md](tables/DB07_报价管理/19_Quotations.md) — 司机报价主表
- [DB07/QuotationRecords.md](tables/DB07_报价管理/20_QuotationRecords.md) — 报价操作历史表
- [DB08/FreightDeals.md](tables/DB08_撮合成交记录/21_FreightDeals.md) — 撮合成交主表
- [DB08/FreightDealRecords.md](tables/DB08_撮合成交记录/22_FreightDealRecords.md) — 成交操作历史表
- [DB13/FileRecords.md](tables/DB13_系统基础设施/23_FileRecords.md) — 文件元数据表
- [DB13/SystemConfigurations.md](tables/DB13_系统基础设施/24_SystemConfigurations.md) — 系统配置表
- [DB13/AuditLogs.md](tables/DB13_系统基础设施/25_AuditLogs.md) — 系统审计日志表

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
