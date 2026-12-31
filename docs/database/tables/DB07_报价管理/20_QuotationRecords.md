# DB07-20 QuotationRecords（报价操作历史表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存报价提交、金额调整、议价、接受、拒绝、撤回、失效和成交等不可变历史。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
RecordNo | VARCHAR(32) | NO | 服务端生成 | 历史编号
QuotationId | BIGINT | NO | 无 | 报价
SequenceNumber | INT | NO | 事务内分配 | 同一报价内递增序号
FreightVersion | INT | NO | 无 | 对应货源版本
ActionType | TINYINT | NO | 无 | 1提交、2司机修改、3货主议价、4司机新金额、5接受、6拒绝、7撤回、8失效、9成交、10司机接受货主金额
PreviousAmount | DECIMAL(18,2) | YES | NULL | 操作前金额
CurrentAmount | DECIMAL(18,2) | YES | NULL | 操作后金额
PreviousStatus | TINYINT | YES | NULL | 操作前状态
CurrentStatus | TINYINT | YES | NULL | 操作后状态
OperatorUserId | BIGINT | YES | NULL | 操作人
OperatorType | TINYINT | NO | 无 | 1司机、2货主、3系统、4平台后台管理员
Remark | NVARCHAR(500) | YES | NULL | 操作说明
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 操作时间

## 3. 主键、外键与约束

- PK：Id；UNIQUE：RecordNo。
- FK：QuotationId → Quotations；OperatorUserId → Users，NO ACTION。
- UNIQUE：`(QuotationId,SequenceNumber)`。
- CHECK：SequenceNumber>=1；FreightVersion>=1；ActionType IN (1..10)；OperatorType IN (1..4)；金额非空时>0；状态非空时 IN (1..7)。

## 4. 索引设计

- UX：RecordNo；`(QuotationId,SequenceNumber)`。
- IX：`(QuotationId,CreatedAt)`；`(OperatorUserId,CreatedAt)`。

## 5. 业务规则与状态说明

- 首次报价 PreviousAmount 为空，CurrentAmount 为首次金额。
- 金额变化必须记录前后金额；状态变化不改金额时允许金额相同。
- SequenceNumber 不得使用无锁 MAX+1；应锁定报价主表后分配。
- Quotations 更新与记录 INSERT 同事务；历史只新增。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.QuotationRecords (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuotationRecords PRIMARY KEY,
    RecordNo VARCHAR(32) NOT NULL,
    QuotationId BIGINT NOT NULL,
    SequenceNumber INT NOT NULL,
    FreightVersion INT NOT NULL,
    ActionType TINYINT NOT NULL,
    PreviousAmount DECIMAL(18,2) NULL,
    CurrentAmount DECIMAL(18,2) NULL,
    PreviousStatus TINYINT NULL,
    CurrentStatus TINYINT NULL,
    OperatorUserId BIGINT NULL,
    OperatorType TINYINT NOT NULL,
    Remark NVARCHAR(500) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_QuotationRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_QuotationRecords_No UNIQUE (RecordNo),
    CONSTRAINT UQ_QuotationRecords_Sequence UNIQUE (QuotationId,SequenceNumber),
    CONSTRAINT FK_QuotationRecords_Quotation FOREIGN KEY (QuotationId) REFERENCES dbo.Quotations(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_QuotationRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_QuotationRecords_Sequence CHECK (SequenceNumber>=1),
    CONSTRAINT CK_QuotationRecords_Version CHECK (FreightVersion>=1),
    CONSTRAINT CK_QuotationRecords_Action CHECK (ActionType IN (1,2,3,4,5,6,7,8,9,10)),
    CONSTRAINT CK_QuotationRecords_Operator CHECK (OperatorType IN (1,2,3,4)),
    CONSTRAINT CK_QuotationRecords_Amounts CHECK ((PreviousAmount IS NULL OR PreviousAmount>0) AND (CurrentAmount IS NULL OR CurrentAmount>0))
);
CREATE INDEX IX_QuotationRecords_Quotation_Time ON dbo.QuotationRecords(QuotationId,CreatedAt);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

