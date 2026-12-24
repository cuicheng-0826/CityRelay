# DB07-19 Quotations（报价主表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存司机针对货源提交的当前报价状态与最终报价条件。每位司机对同一货源最多只能存在一份待处理报价。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
QuotationNo | VARCHAR(32) | NO | 服务端生成 | 报价编号
FreightId | BIGINT | NO | 无 | 货源
DriverId | BIGINT | NO | 无 | 报价司机
VehicleId | BIGINT | NO | 无 | 报价车辆
FreightVersion | INT | NO | 无 | 提交时货源业务版本
QuotationAmount | DECIMAL(18,2) | NO | 无 | 当前报价金额，必须>0
CurrencyCode | CHAR(3) | NO | 'CNY' | 币种，必须与货源一致
QuotationRemark | NVARCHAR(500) | YES | NULL | 报价备注
QuotationStatus | TINYINT | NO | 1 | 1待确认、2议价中、3已接受中间态、4拒绝、5撤回、6失效、7成交
NegotiationRound | INT | NO | 0 | 议价轮次
SubmittedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 提交时间
LastNegotiatedAt | DATETIME2(3) | YES | NULL | 最近议价时间
AcceptedAt | DATETIME2(3) | YES | NULL | 接受时间
RejectedAt | DATETIME2(3) | YES | NULL | 拒绝时间
WithdrawnAt | DATETIME2(3) | YES | NULL | 撤回时间
InvalidatedAt | DATETIME2(3) | YES | NULL | 失效时间
VehiclePlateNumberSnapshot | NVARCHAR(20) | NO | 无 | 报价时车牌快照
VehicleTypeSnapshot | TINYINT | NO | 无 | 报价时车型快照
VehicleLengthSnapshot | DECIMAL(5,2) | YES | NULL | 报价时车长快照
VehicleLoadWeightSnapshot | DECIMAL(10,3) | YES | NULL | 报价时载重快照
IsActive | BIT | NO | 1 | 是否占用待处理报价名额
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：QuotationNo。
- FK：FreightId → Freights；DriverId → Drivers；VehicleId → Vehicles，NO ACTION。
- UNIQUE 候选键：`(Id,FreightId,DriverId,VehicleId,FreightVersion)`，供 FreightDeals 复合 FK 使用。
- CHECK：QuotationAmount>0；FreightVersion>=1；NegotiationRound>=0；VehicleTypeSnapshot IN (1..8)；快照尺寸非空时>0。
- CHECK：状态 1/2 时 IsActive=1；状态 3/4/5/6/7 时 IsActive=0。

## 4. 索引设计

- UX：QuotationNo。
- 过滤 UX：`(FreightId,DriverId) WHERE IsActive=1`。
- IX：`(FreightId,QuotationStatus)`；`(DriverId,CreatedAt)`；`VehicleId`。

## 5. 业务规则与状态说明

- 固定价模式报价金额必须等于 ExpectedPrice；自由报价金额由司机提出；固定价可议价允许不同。
- 提交/接受时检查货源版本、司机审核、车辆状态/审核、证件有效性、授权关系。
- FreightVersion 不匹配的报价不得被接受。
- 状态 3 仅作为接受成交事务中的中间状态；最终应在同一事务改为 7。
- IsActive 仅代表待处理名额，不代表历史是否有效。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Quotations (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Quotations PRIMARY KEY,
    QuotationNo VARCHAR(32) NOT NULL,
    FreightId BIGINT NOT NULL,
    DriverId BIGINT NOT NULL,
    VehicleId BIGINT NOT NULL,
    FreightVersion INT NOT NULL,
    QuotationAmount DECIMAL(18,2) NOT NULL,
    CurrencyCode CHAR(3) NOT NULL CONSTRAINT DF_Quotations_Currency DEFAULT ('CNY'),
    QuotationRemark NVARCHAR(500) NULL,
    QuotationStatus TINYINT NOT NULL CONSTRAINT DF_Quotations_Status DEFAULT (1),
    NegotiationRound INT NOT NULL CONSTRAINT DF_Quotations_NegotiationRound DEFAULT (0),
    SubmittedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Quotations_SubmittedAt DEFAULT (SYSUTCDATETIME()),
    LastNegotiatedAt DATETIME2(3) NULL,
    AcceptedAt DATETIME2(3) NULL,
    RejectedAt DATETIME2(3) NULL,
    WithdrawnAt DATETIME2(3) NULL,
    InvalidatedAt DATETIME2(3) NULL,
    VehiclePlateNumberSnapshot NVARCHAR(20) NOT NULL,
    VehicleTypeSnapshot TINYINT NOT NULL,
    VehicleLengthSnapshot DECIMAL(5,2) NULL,
    VehicleLoadWeightSnapshot DECIMAL(10,3) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Quotations_IsActive DEFAULT (1),
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Quotations_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Quotations_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_Quotations_No UNIQUE (QuotationNo),
    CONSTRAINT FK_Quotations_Freight FOREIGN KEY (FreightId) REFERENCES dbo.Freights(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Quotations_Driver FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Quotations_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id) ON DELETE NO ACTION,
    CONSTRAINT UQ_Quotations_DealMatch UNIQUE (Id,FreightId,DriverId,VehicleId,FreightVersion),
    CONSTRAINT CK_Quotations_Amount CHECK (QuotationAmount>0),
    CONSTRAINT CK_Quotations_Version CHECK (FreightVersion>=1),
    CONSTRAINT CK_Quotations_Round CHECK (NegotiationRound>=0),
    CONSTRAINT CK_Quotations_Status CHECK (QuotationStatus IN (1,2,3,4,5,6,7)),
    CONSTRAINT CK_Quotations_Active CHECK ((QuotationStatus IN (1,2) AND IsActive=1) OR (QuotationStatus IN (3,4,5,6,7) AND IsActive=0)),
    CONSTRAINT CK_Quotations_VehicleSnapshot CHECK (VehicleTypeSnapshot IN (1,2,3,4,5,6,7,8) AND (VehicleLengthSnapshot IS NULL OR VehicleLengthSnapshot>0) AND (VehicleLoadWeightSnapshot IS NULL OR VehicleLoadWeightSnapshot>0))
);
CREATE UNIQUE INDEX UX_Quotations_Active_Freight_Driver ON dbo.Quotations(FreightId,DriverId) WHERE IsActive=1;
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

