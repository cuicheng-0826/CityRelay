# DB04-10 DriverAuditRecords（司机审核记录表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

只新增保存司机档案的提交、审核通过、拒绝和重新提交等审核历史。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
AuditRecordNo | VARCHAR(32) | NO | 服务端生成 | 审核记录编号
DriverId | BIGINT | NO | 无 | 司机
AuditAction | TINYINT | NO | 无 | 1提交、2通过、3拒绝、4重新提交
PreviousAuditStatus | TINYINT | YES | NULL | 操作前审核状态
CurrentAuditStatus | TINYINT | NO | 无 | 操作后审核状态
AuditRemark | NVARCHAR(500) | YES | NULL | 审核意见
OperatorUserId | BIGINT | YES | NULL | 操作人
OperatorType | TINYINT | NO | 无 | 1普通用户、2平台后台管理员、3系统
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 操作时间

## 3. 主键、外键与约束

- PK：Id；UNIQUE：AuditRecordNo。
- FK：DriverId → Drivers；OperatorUserId → Users，NO ACTION。
- CHECK：AuditAction IN (1,2,3,4)；状态值 IN (1,2,3,4)；OperatorType IN (1,2,3)。

## 4. 索引设计

- UX：AuditRecordNo。
- IX：`(DriverId,CreatedAt)`；`(OperatorUserId,CreatedAt)`。

## 5. 业务规则与状态说明

- 每次状态转换新增一条记录，不更新旧记录。
- Drivers.AuditStatus 与本表 INSERT 同事务。
- 管理员审核必须校验后台审核权限；系统操作 OperatorUserId 可空且 OperatorType=3。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.DriverAuditRecords (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DriverAuditRecords PRIMARY KEY,
    AuditRecordNo VARCHAR(32) NOT NULL,
    DriverId BIGINT NOT NULL,
    AuditAction TINYINT NOT NULL,
    PreviousAuditStatus TINYINT NULL,
    CurrentAuditStatus TINYINT NOT NULL,
    AuditRemark NVARCHAR(500) NULL,
    OperatorUserId BIGINT NULL,
    OperatorType TINYINT NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_DriverAuditRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_DriverAuditRecords_No UNIQUE (AuditRecordNo),
    CONSTRAINT FK_DriverAuditRecords_Driver FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverAuditRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_DriverAuditRecords_Action CHECK (AuditAction IN (1,2,3,4)),
    CONSTRAINT CK_DriverAuditRecords_Status CHECK ((PreviousAuditStatus IS NULL OR PreviousAuditStatus IN (1,2,3,4)) AND CurrentAuditStatus IN (1,2,3,4)),
    CONSTRAINT CK_DriverAuditRecords_Operator CHECK (OperatorType IN (1,2,3))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

