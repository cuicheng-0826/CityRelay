# 城际物流平台 V1.0 — SQL Server 建库脚本 R3.1

## 文件
- `01_城际物流平台_V1.0_完整建库脚本_R3.1.sql`：25 张表、约束、索引、延迟外键及复合外键。
- `02_建库后结构核验.sql`：建库后检查表数量、外键删除规则、关键过滤索引和复合外键。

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
本版本是按 R3.0 单表设计文档拼装并补充跨表关系的候选建库脚本。当前环境未连接目标 SQL Server，未实际执行 DDL，也未生成/验证 EF Core Migration。执行前仍需 DBA/开发人员进行 SQL Server 语法、索引键长度、约束与业务测试验证。
