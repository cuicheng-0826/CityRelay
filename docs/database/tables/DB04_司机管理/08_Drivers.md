# DB04-08 Drivers（司机档案表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core
- 现行结构变更（2026-12-31 经项目负责人批准，`driver-reregistration`）：删除 `UQ_Drivers_UserId UNIQUE (UserId)`，改为过滤唯一索引 `UX_Drivers_UserId_Active ON dbo.Drivers(UserId) WHERE DriverStatus <> 3`；同一用户最多保留一份未注销司机档案，已注销历史档案可多条；`R3.1` 建库脚本未修改，EF 迁移见 `20261231113100_DriverReregistration`。

## 1. 表用途与边界

保存用户申请成为司机后的业务档案。司机与 Users 原为一对一，2026-12-31 起为「同一用户最多一份未注销档案 + 多条已注销历史档案」；一个个人用户可同时发布货源和作为司机报价。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
DriverNo | VARCHAR(32) | NO | 服务端生成 | 司机业务编号
UserId | BIGINT | NO | 无 | 关联用户，唯一
DriverName | NVARCHAR(50) | NO | 无 | 司机真实姓名
DriverStatus | TINYINT | NO | 1 | 1正常、2禁用、3注销
AuditStatus | TINYINT | NO | 1 | 1未提交、2待审核、3通过、4拒绝
LastAuditRemark | NVARCHAR(500) | YES | NULL | 最近审核意见
LastAuditedByUserId | BIGINT | YES | NULL | 最近审核人
LastAuditedAt | DATETIME2(3) | YES | NULL | 最近审核时间
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：DriverNo；`UserId` 唯一约束 `UQ_Drivers_UserId` 已于 2026-12-31 删除（改为第 4 节的过滤唯一索引）。
- FK：UserId → Users；LastAuditedByUserId → Users，NO ACTION。
- CHECK：DriverStatus IN (1,2,3)；AuditStatus IN (1,2,3,4)。

## 4. 索引设计

- UX：DriverNo（唯一）；`UX_Drivers_UserId_Active ON (UserId) WHERE DriverStatus <> 3`（过滤唯一，2026-12-31 起，取代原 `UQ_Drivers_UserId`）。
- IX：`(DriverStatus,AuditStatus)`。

## 5. 业务规则与状态说明

- 报价资格要求用户正常、司机正常、审核通过，并且所需证件有效。
- 最近审核意见只存当前快照，审核历史写 DriverAuditRecords。
- 审核主表更新与审核记录新增同事务。
- 同一用户最多一份未注销（DriverStatus ≠ 3）档案；注销后可重新建立新档案（新 `DriverNo`、状态正常、审核未提交），旧注销档案保留为历史且不可修改，已注销档案不参与待审核列表也不可审核。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Drivers (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Drivers PRIMARY KEY,
    DriverNo VARCHAR(32) NOT NULL,
    UserId BIGINT NOT NULL,
    DriverName NVARCHAR(50) NOT NULL,
    DriverStatus TINYINT NOT NULL CONSTRAINT DF_Drivers_Status DEFAULT (1),
    AuditStatus TINYINT NOT NULL CONSTRAINT DF_Drivers_AuditStatus DEFAULT (1),
    LastAuditRemark NVARCHAR(500) NULL,
    LastAuditedByUserId BIGINT NULL,
    LastAuditedAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Drivers_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Drivers_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_Drivers_DriverNo UNIQUE (DriverNo),
    CONSTRAINT UQ_Drivers_UserId UNIQUE (UserId),
    CONSTRAINT FK_Drivers_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Drivers_Auditor FOREIGN KEY (LastAuditedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_Drivers_Status CHECK (DriverStatus IN (1,2,3)),
    CONSTRAINT CK_Drivers_AuditStatus CHECK (AuditStatus IN (1,2,3,4))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

