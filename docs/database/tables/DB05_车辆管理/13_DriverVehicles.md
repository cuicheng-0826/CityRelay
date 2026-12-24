# DB05-13 DriverVehicles（司机车辆授权关系表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

记录司机本人车辆使用关系或车主对司机的授权关系，保留多段历史授权。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
DriverId | BIGINT | NO | 无 | 司机
VehicleId | BIGINT | NO | 无 | 车辆
AuthorizationType | TINYINT | NO | 无 | 1本人使用、2车主授权
AuthorizationStatus | TINYINT | NO | 1 | 1有效、2撤销、3过期
StartAt | DATETIME2(3) | NO | 无 | 授权开始时间
EndAt | DATETIME2(3) | YES | NULL | 授权结束时间，NULL 表示无结束时间
AuthorizedByUserId | BIGINT | YES | NULL | 授权人/车主
RevokedByUserId | BIGINT | YES | NULL | 撤销人
RevokedAt | DATETIME2(3) | YES | NULL | 撤销时间
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间

## 3. 主键、外键与约束

- PK：Id。
- FK：DriverId → Drivers；VehicleId → Vehicles；AuthorizedByUserId、RevokedByUserId → Users，NO ACTION。
- CHECK：AuthorizationType IN (1,2)；AuthorizationStatus IN (1,2,3)；EndAt IS NULL OR EndAt > StartAt。
- 不建立 DriverId+VehicleId 永久唯一约束。

## 4. 索引设计

- IX：`(DriverId,VehicleId,AuthorizationStatus,StartAt,EndAt)`。
- IX：`(VehicleId,AuthorizationStatus,StartAt,EndAt)`。
- 不用普通唯一索引模拟任意时间区间不重叠。

## 5. 业务规则与状态说明

- 授权区间为半开区间 `[StartAt,EndAt)`。
- 同一 DriverId+VehicleId 的有效授权时间段不得重叠。
- 创建/延长授权时，在事务中锁定该组合记录，检查区间交集；并发事务必须串行化或使用等效应用锁策略。
- AuthorizationType=1 要求 Drivers.UserId=Vehicles.OwnerUserId；Type=2 必须由车主确认。
- 报价提交和接受时重新检查当前时刻授权有效。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.DriverVehicles (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DriverVehicles PRIMARY KEY,
    DriverId BIGINT NOT NULL,
    VehicleId BIGINT NOT NULL,
    AuthorizationType TINYINT NOT NULL,
    AuthorizationStatus TINYINT NOT NULL CONSTRAINT DF_DriverVehicles_Status DEFAULT (1),
    StartAt DATETIME2(3) NOT NULL,
    EndAt DATETIME2(3) NULL,
    AuthorizedByUserId BIGINT NULL,
    RevokedByUserId BIGINT NULL,
    RevokedAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_DriverVehicles_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_DriverVehicles_Driver FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverVehicles_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverVehicles_AuthorizedBy FOREIGN KEY (AuthorizedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverVehicles_RevokedBy FOREIGN KEY (RevokedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_DriverVehicles_Type CHECK (AuthorizationType IN (1,2)),
    CONSTRAINT CK_DriverVehicles_Status CHECK (AuthorizationStatus IN (1,2,3)),
    CONSTRAINT CK_DriverVehicles_Range CHECK (EndAt IS NULL OR EndAt>StartAt),
    CONSTRAINT CK_DriverVehicles_Revoked CHECK ((AuthorizationStatus=2 AND RevokedAt IS NOT NULL) OR AuthorizationStatus<>2)
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

