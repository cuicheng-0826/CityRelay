# DB05-14 VehicleAuditRecords（车辆审核记录表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存车辆资料审核的完整历史，仅新增，不覆盖既有审核记录。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
AuditRecordNo | VARCHAR(32) | NO | 服务端生成 | 审核记录编号
VehicleId | BIGINT | NO | 无 | 车辆
AuditAction | TINYINT | NO | 无 | 1提交、2通过、3拒绝、4重新提交
PreviousAuditStatus | TINYINT | YES | NULL | 操作前状态
CurrentAuditStatus | TINYINT | NO | 无 | 操作后状态
AuditRemark | NVARCHAR(500) | YES | NULL | 审核意见
OperatorUserId | BIGINT | YES | NULL | 操作人
OperatorType | TINYINT | NO | 无 | 1普通用户、2平台后台管理员、3系统
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 操作时间

## 3. 主键、外键与约束

- PK：Id；UNIQUE：AuditRecordNo。
- FK：VehicleId → Vehicles；OperatorUserId → Users，NO ACTION。
- CHECK：AuditAction IN (1,2,3,4)；审核状态 IN (1,2,3,4)；OperatorType IN (1,2,3)。

## 4. 索引设计

- UX：AuditRecordNo。
- IX：`(VehicleId,CreatedAt)`；`(OperatorUserId,CreatedAt)`。

## 5. 业务规则与状态说明

- 主表审核状态更新与审核记录新增同事务。
- 审核人必须具备后台审核权限。
- 记录只新增，不允许普通业务修改或删除。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.VehicleAuditRecords (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_VehicleAuditRecords PRIMARY KEY,
    AuditRecordNo VARCHAR(32) NOT NULL,
    VehicleId BIGINT NOT NULL,
    AuditAction TINYINT NOT NULL,
    PreviousAuditStatus TINYINT NULL,
    CurrentAuditStatus TINYINT NOT NULL,
    AuditRemark NVARCHAR(500) NULL,
    OperatorUserId BIGINT NULL,
    OperatorType TINYINT NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_VehicleAuditRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_VehicleAuditRecords_No UNIQUE (AuditRecordNo),
    CONSTRAINT FK_VehicleAuditRecords_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_VehicleAuditRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_VehicleAuditRecords_Action CHECK (AuditAction IN (1,2,3,4)),
    CONSTRAINT CK_VehicleAuditRecords_Status CHECK ((PreviousAuditStatus IS NULL OR PreviousAuditStatus IN (1,2,3,4)) AND CurrentAuditStatus IN (1,2,3,4)),
    CONSTRAINT CK_VehicleAuditRecords_Operator CHECK (OperatorType IN (1,2,3))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

