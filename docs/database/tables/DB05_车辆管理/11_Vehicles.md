# DB05-11 Vehicles（车辆主表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存车辆基本资料、归属、车辆状态与审核状态。车辆归属个人用户，不建立企业车辆关系。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
VehicleNo | VARCHAR(32) | NO | 服务端生成 | 车辆业务编号
OwnerUserId | BIGINT | NO | 无 | 车辆所有人用户
PlateNumber | NVARCHAR(20) | NO | 无 | 展示车牌
PlateNumberNormalized | NVARCHAR(20) | NO | 服务端规范化 | 用于唯一判断
VehicleType | TINYINT | NO | 无 | 1平板、2高栏、3厢式、4仓栅、5自卸、6冷藏、7牵引、8其他
VehicleLength | DECIMAL(5,2) | YES | NULL | 车辆长度（米）
LoadWeight | DECIMAL(10,3) | YES | NULL | 核定/可承载重量（吨，口径需产品统一）
VehicleStatus | TINYINT | NO | 1 | 1正常、2禁用、3注销
AuditStatus | TINYINT | NO | 1 | 1未提交、2待审核、3通过、4拒绝
LastAuditRemark | NVARCHAR(500) | YES | NULL | 最近审核意见
LastAuditedByUserId | BIGINT | YES | NULL | 最近审核人
LastAuditedAt | DATETIME2(3) | YES | NULL | 最近审核时间
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：VehicleNo。
- FK：OwnerUserId、LastAuditedByUserId → Users；NO ACTION。
- CHECK：车型 IN (1..8)；VehicleStatus IN (1,2,3)；AuditStatus IN (1,2,3,4)；长度/载重非空时 >0。
- 过滤唯一索引：PlateNumberNormalized WHERE VehicleStatus <> 3。

## 4. 索引设计

- UX：VehicleNo。
- 过滤 UX：PlateNumberNormalized（未注销车辆）。
- IX：`(OwnerUserId,VehicleStatus)`；`(VehicleStatus,AuditStatus)`。

## 5. 业务规则与状态说明

- 禁用车辆仍占用车牌；注销车辆释放车牌。
- 报价提交和接受时均检查车辆正常、审核通过。
- 车型枚举必须与 Freights、成交快照一致。
- LoadWeight 的业务口径（核定载重/可用载重）应在产品字段说明中固定，不可混用。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Vehicles (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vehicles PRIMARY KEY,
    VehicleNo VARCHAR(32) NOT NULL,
    OwnerUserId BIGINT NOT NULL,
    PlateNumber NVARCHAR(20) NOT NULL,
    PlateNumberNormalized NVARCHAR(20) NOT NULL,
    VehicleType TINYINT NOT NULL,
    VehicleLength DECIMAL(5,2) NULL,
    LoadWeight DECIMAL(10,3) NULL,
    VehicleStatus TINYINT NOT NULL CONSTRAINT DF_Vehicles_Status DEFAULT (1),
    AuditStatus TINYINT NOT NULL CONSTRAINT DF_Vehicles_AuditStatus DEFAULT (1),
    LastAuditRemark NVARCHAR(500) NULL,
    LastAuditedByUserId BIGINT NULL,
    LastAuditedAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Vehicles_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Vehicles_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_Vehicles_VehicleNo UNIQUE (VehicleNo),
    CONSTRAINT FK_Vehicles_Owner FOREIGN KEY (OwnerUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Vehicles_Auditor FOREIGN KEY (LastAuditedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_Vehicles_Type CHECK (VehicleType IN (1,2,3,4,5,6,7,8)),
    CONSTRAINT CK_Vehicles_Status CHECK (VehicleStatus IN (1,2,3)),
    CONSTRAINT CK_Vehicles_AuditStatus CHECK (AuditStatus IN (1,2,3,4)),
    CONSTRAINT CK_Vehicles_Dimensions CHECK ((VehicleLength IS NULL OR VehicleLength>0) AND (LoadWeight IS NULL OR LoadWeight>0))
);
CREATE UNIQUE INDEX UX_Vehicles_Plate_Active ON dbo.Vehicles(PlateNumberNormalized) WHERE VehicleStatus<>3;
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

