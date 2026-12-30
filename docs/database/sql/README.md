# 城际物流平台 V1.0 — SQL Server 建库脚本 R3.1

## 文件
- `01_城际物流平台_V1.0_完整建库脚本_R3.1.sql`：25 张表、约束、索引、延迟外键及复合外键。
- `02_建库后结构核验.sql`：建库后检查表数量、外键删除规则、关键过滤索引和复合外键。
- `03_EF模型与基线结构比对.sql`：把 EF Core 模型库/迁移库与 R3.1 基线库逐项比对（表、列、外键、索引、CHECK、默认约束），用于消除结构差异的自动化核验。

## 本次建库顺序
1. Users、Roles、Permissions
2. FileRecords（先依赖 Users）
3. Drivers、Vehicles、Freights
4. 用户身份/会话、角色关联
5. 司机/车辆证件及审核历史、车辆授权
6. 货源目标、附件、审核历史
7. Quotations、QuotationRecords
8. FreightDeals、FreightDealRecords
9. SystemConfigurations、AuditLogs
10. 延迟添加 Users.AvatarFileId 与成交复合外键

## 执行前提
- 目标为 SQL Server 2019+。
- 在一个新建的空业务数据库中执行；本脚本不是升级脚本，不可直接重复执行。
- 使用具备 CREATE TABLE、ALTER、CREATE INDEX 权限的数据库账号。
- 建议先在隔离测试库执行，再纳入 EF Core Migration/部署流水线。
- 脚本开头已强制 `SET QUOTED_IDENTIFIER ON` 与 `SET ANSI_NULLS ON`：过滤唯一索引依赖该设置，部分客户端（sqlcmd/ODBC 默认 `QUOTED_IDENTIFIER OFF`）否则会在建索引时报 `Msg 1934`。

## 明确未由 DDL 单独解决的业务规则
- DriverVehicles 同一司机/车辆授权区间不得重叠：服务事务中加锁并检查半开区间 `[StartAt, EndAt)`。
- FreightTargets 与 Freights.VisibilityType 的跨表一致性。
- FreightVersion 变化时旧报价失效并写报价历史的原子事务。
- 报价提交/接受时重新检查账户、司机、车辆、证件、授权、货源状态和版本。
- 报价接受、成交创建、其他报价失效、货源变成交的单事务。
- 报价/成交历史 SequenceNumber 的并发安全分配。
- 货主/司机资源归属、权限校验及审核状态机。
- `UpdatedAt` 的 UPDATE 维护由 EF Core 统一实现；数据库 DEFAULT 只负责 INSERT。

## 特别说明
本版本是按 R3.0 单表设计文档拼装并补充跨表关系的建库脚本，已于 2026-12-29 在 SQL Server 2025 隔离测试库实际执行成功，并通过 `02_建库后结构核验.sql` 核验：25 张表全部存在，外键删除策略全部为 NO ACTION，5 个关键过滤唯一索引与 3 个复合外键全部命中。执行环境为验证库 `CityRelay_R31_Verify`，该库保留在本地实例中可复查。

尚未完成的是 EF Core 侧的等价验证：当前实体与 Fluent API 和 R3.1 基线存在结构性差异，且尚未生成或验证 Migration。差异清单与需确认事项见 `docs/database/06-R3.1建库核验与差异报告.md`。

> 2026-12-30 更新：EF Core 侧等价验证已完成。外键命名与 EF 自动外键索引差异已消除；初始 Migration `20261230091620_InitialCreate` 已在 `CityRelay_Migration_Verify` 实际执行，并与 R3.1 基线逐项比对差异归零（默认约束命名差异经确认作为已知差异保留）。结论见 06 报告第 11 节。
