# DB08-22 FreightDealRecords（成交操作历史表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

记录成交创建、解除申请、解除确认、拒绝解除和管理员取消等操作历史。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
RecordNo | VARCHAR(32) | NO | 服务端生成 | 历史编号
DealId | BIGINT | NO | 无 | 成交记录
SequenceNumber | INT | NO | 事务内分配 | 成交内递增序号
ActionType | TINYINT | NO | 无 | 1成交创建、2申请解除、3确认解除、4拒绝解除、5管理员取消
PreviousDealStatus | TINYINT | YES | NULL | 操作前状态
CurrentDealStatus | TINYINT | NO | 无 | 操作后状态
OperatorUserId | BIGINT | YES | NULL | 操作人
OperatorType | TINYINT | NO | 无 | 1司机、2货主、3系统、4平台后台管理员
Reason | NVARCHAR(500) | YES | NULL | 原因
Remark | NVARCHAR(500) | YES | NULL | 备注
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 操作时间

## 3. 主键、外键与约束

- PK：Id；UNIQUE：RecordNo。
- FK：DealId → FreightDeals；OperatorUserId → Users，NO ACTION。
- UNIQUE：`(DealId,SequenceNumber)`。
- CHECK：SequenceNumber>=1；ActionType IN (1..5)；状态值 IN (1..4)；OperatorType IN (1..4)。

## 4. 索引设计

- UX：RecordNo；`(DealId,SequenceNumber)`。
- IX：`(DealId,CreatedAt)`；`(OperatorUserId,CreatedAt)`。

## 5. 业务规则与状态说明

- 序号必须并发安全分配，不可无锁 MAX+1。
- 主表状态更新与历史 INSERT 同事务。
- 历史只新增，不允许普通业务修改/删除。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.FreightDealRecords (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightDealRecords PRIMARY KEY,
    RecordNo VARCHAR(32) NOT NULL,
    DealId BIGINT NOT NULL,
    SequenceNumber INT NOT NULL,
    ActionType TINYINT NOT NULL,
    PreviousDealStatus TINYINT NULL,
    CurrentDealStatus TINYINT NOT NULL,
    OperatorUserId BIGINT NULL,
    OperatorType TINYINT NOT NULL,
    Reason NVARCHAR(500) NULL,
    Remark NVARCHAR(500) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightDealRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_FreightDealRecords_No UNIQUE (RecordNo),
    CONSTRAINT UQ_FreightDealRecords_Sequence UNIQUE (DealId,SequenceNumber),
    CONSTRAINT FK_FreightDealRecords_Deal FOREIGN KEY (DealId) REFERENCES dbo.FreightDeals(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDealRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_FreightDealRecords_Sequence CHECK (SequenceNumber>=1),
    CONSTRAINT CK_FreightDealRecords_Action CHECK (ActionType IN (1,2,3,4,5)),
    CONSTRAINT CK_FreightDealRecords_Status CHECK ((PreviousDealStatus IS NULL OR PreviousDealStatus IN (1,2,3,4)) AND CurrentDealStatus IN (1,2,3,4)),
    CONSTRAINT CK_FreightDealRecords_Operator CHECK (OperatorType IN (1,2,3,4))
);
CREATE INDEX IX_FreightDealRecords_Deal_Time ON dbo.FreightDealRecords(DealId,CreatedAt);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

