# DB06-16 FreightTargets（指定司机名单表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

记录货主针对指定货源设置的目标司机名单。该表仅用于货源可见性/优先级规则，不是司机授权表。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
FreightId | BIGINT | NO | 无 | 货源
TargetDriverId | BIGINT | NO | 无 | 被指定司机
CreatedByUserId | BIGINT | NO | 无 | 创建操作人
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间

## 3. 主键、外键与约束

- PK：Id。
- FK：FreightId → Freights；TargetDriverId → Drivers；CreatedByUserId → Users，NO ACTION。
- UNIQUE：`(FreightId,TargetDriverId)`。

## 4. 索引设计

- UX：`(FreightId,TargetDriverId)`。
- IX：`(TargetDriverId,FreightId)`。

## 5. 业务规则与状态说明

- 只能由货源 PublisherUserId 本人维护。
- VisibilityType=2 至少一条目标司机记录；VisibilityType=1 不允许存在目标记录；VisibilityType=3 可存在目标记录但货源仍公开。
- 跨表数量/可见性校验应在创建、删除名单和修改货源可见性时同事务执行。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.FreightTargets (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightTargets PRIMARY KEY,
    FreightId BIGINT NOT NULL,
    TargetDriverId BIGINT NOT NULL,
    CreatedByUserId BIGINT NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightTargets_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_FreightTargets_Freight FOREIGN KEY (FreightId) REFERENCES dbo.Freights(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightTargets_Driver FOREIGN KEY (TargetDriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightTargets_Creator FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT UQ_FreightTargets_Freight_Driver UNIQUE (FreightId,TargetDriverId)
);
CREATE INDEX IX_FreightTargets_Driver_Freight ON dbo.FreightTargets(TargetDriverId,FreightId);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

