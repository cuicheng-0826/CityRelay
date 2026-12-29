# DB08-21 FreightDeals（撮合成交主表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

记录货主接受司机报价后形成的撮合结果。它是双方达成信息撮合的证明，不是运输订单，不承载运输履约流程。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
DealNo | VARCHAR(32) | NO | 服务端生成 | 成交编号
FreightId | BIGINT | NO | 无 | 货源
QuotationId | BIGINT | NO | 无 | 成交报价
PublisherUserId | BIGINT | NO | 无 | 成交货主
DriverId | BIGINT | NO | 无 | 成交司机
VehicleId | BIGINT | NO | 无 | 成交车辆
FreightVersion | INT | NO | 无 | 成交货源版本
DealAmount | DECIMAL(18,2) | NO | 无 | 成交金额
CurrencyCode | CHAR(3) | NO | 'CNY' | 成交币种
DealStatus | TINYINT | NO | 1 | 1有效、2解除处理中、3已解除、4已取消
DealRemark | NVARCHAR(500) | YES | NULL | 成交备注
AcceptedAt | DATETIME2(3) | NO | 无 | 货主接受时间
CloseRequestedByUserId | BIGINT | YES | NULL | 当前解除申请人
CloseRequestedAt | DATETIME2(3) | YES | NULL | 当前解除申请时间
CloseRequestReason | NVARCHAR(500) | YES | NULL | 当前解除申请原因
ClosedAt | DATETIME2(3) | YES | NULL | 最终关闭时间
ClosedByUserId | BIGINT | YES | NULL | 最终关闭操作人
CloseReason | NVARCHAR(500) | YES | NULL | 最终关闭原因
FreightTitleSnapshot | NVARCHAR(100) | NO | 无 | 成交时货源标题
CargoNameSnapshot | NVARCHAR(100) | NO | 无 | 货物名称
CargoDescriptionSnapshot | NVARCHAR(1000) | YES | NULL | 货物描述快照
WeightSnapshot | DECIMAL(10,3) | YES | NULL | 重量快照
WeightUnitSnapshot | TINYINT | YES | NULL | 重量单位
VolumeSnapshot | DECIMAL(10,3) | YES | NULL | 体积快照
VolumeUnitSnapshot | TINYINT | YES | NULL | 体积单位
QuantitySnapshot | DECIMAL(10,3) | YES | NULL | 数量快照
QuantityUnitSnapshot | TINYINT | YES | NULL | 数量单位
OriginProvinceCodeSnapshot | VARCHAR(12) | NO | 无 | 起点省
OriginCityCodeSnapshot | VARCHAR(12) | NO | 无 | 起点市
OriginDistrictCodeSnapshot | VARCHAR(12) | YES | NULL | 起点区县
OriginAddressCiphertextSnapshot | VARBINARY(1024) | YES | NULL | 起点详细地址密文
DestinationProvinceCodeSnapshot | VARCHAR(12) | NO | 无 | 终点省
DestinationCityCodeSnapshot | VARCHAR(12) | NO | 无 | 终点市
DestinationDistrictCodeSnapshot | VARCHAR(12) | YES | NULL | 终点区县
DestinationAddressCiphertextSnapshot | VARBINARY(1024) | YES | NULL | 终点详细地址密文
LoadingTimeTypeSnapshot | TINYINT | NO | 无 | 装货时间类型
LoadingStartAtSnapshot | DATETIME2(3) | YES | NULL | 装货开始
LoadingEndAtSnapshot | DATETIME2(3) | YES | NULL | 装货结束
RequiredVehicleTypeSnapshot | TINYINT | YES | NULL | 要求车型
VehiclePlateNumberSnapshot | NVARCHAR(20) | NO | 无 | 成交车辆车牌
VehicleTypeSnapshot | TINYINT | NO | 无 | 成交车辆类型
VehicleLengthSnapshot | DECIMAL(5,2) | YES | NULL | 成交车辆长度
VehicleLoadWeightSnapshot | DECIMAL(10,3) | YES | NULL | 成交车辆载重
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：DealNo、FreightId、QuotationId。
- FK：FreightId → Freights；QuotationId → Quotations；PublisherUserId → Users；DriverId → Drivers；VehicleId → Vehicles；关闭操作人/申请人 → Users，均 NO ACTION。
- 复合 FK：`(QuotationId,FreightId,DriverId,VehicleId,FreightVersion)` → Quotations 对应候选键。
- 建议 Freights 建立候选键 `(Id,PublisherUserId,FreightVersion)`，Deals 对应复合 FK，确保货主及版本匹配。
- CHECK：DealAmount>0；FreightVersion>=1；DealStatus IN (1,2,3,4)；状态与解除字段组合一致。
- UNIQUE(FreightId) 保证一货源最多一条成交；UNIQUE(QuotationId) 保证一报价最多成交一次。

## 4. 索引设计

- UX：DealNo、FreightId、QuotationId。
- IX：`(PublisherUserId,CreatedAt)`；`(DriverId,CreatedAt)`；`(VehicleId,CreatedAt)`；`(DealStatus,CreatedAt)`。

## 5. 业务规则与状态说明

- DealAmount/CurrencyCode 必须与最终报价一致；跨表金额/币种一致性在成交事务中校验。
- 接受报价、创建成交、报价最终状态改为 7、其他报价失效、货源状态改为成交必须同一事务。
- 状态 2 必须存在申请人、时间、原因；状态 1 不得存在当前申请字段；状态 3/4 必须存在最终关闭时间与操作人且无当前申请字段。
- 解除被拒绝后状态恢复 1，清空当前申请字段，申请/拒绝过程保存在 FreightDealRecords。
- 不因解除或取消自动重新开放货源。
- 不增加运输节点、签收、GPS、异常等履约字段。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.FreightDeals (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightDeals PRIMARY KEY,
    DealNo VARCHAR(32) NOT NULL,
    FreightId BIGINT NOT NULL,
    QuotationId BIGINT NOT NULL,
    PublisherUserId BIGINT NOT NULL,
    DriverId BIGINT NOT NULL,
    VehicleId BIGINT NOT NULL,
    FreightVersion INT NOT NULL,
    DealAmount DECIMAL(18,2) NOT NULL,
    CurrencyCode CHAR(3) NOT NULL CONSTRAINT DF_FreightDeals_Currency DEFAULT ('CNY'),
    DealStatus TINYINT NOT NULL CONSTRAINT DF_FreightDeals_Status DEFAULT (1),
    DealRemark NVARCHAR(500) NULL,
    AcceptedAt DATETIME2(3) NOT NULL,
    CloseRequestedByUserId BIGINT NULL,
    CloseRequestedAt DATETIME2(3) NULL,
    CloseRequestReason NVARCHAR(500) NULL,
    ClosedAt DATETIME2(3) NULL,
    ClosedByUserId BIGINT NULL,
    CloseReason NVARCHAR(500) NULL,
    FreightTitleSnapshot NVARCHAR(100) NOT NULL,
    CargoNameSnapshot NVARCHAR(100) NOT NULL,
    CargoDescriptionSnapshot NVARCHAR(1000) NULL,
    WeightSnapshot DECIMAL(10,3) NULL, WeightUnitSnapshot TINYINT NULL,
    VolumeSnapshot DECIMAL(10,3) NULL, VolumeUnitSnapshot TINYINT NULL,
    QuantitySnapshot DECIMAL(10,3) NULL, QuantityUnitSnapshot TINYINT NULL,
    OriginProvinceCodeSnapshot VARCHAR(12) NOT NULL,
    OriginCityCodeSnapshot VARCHAR(12) NOT NULL,
    OriginDistrictCodeSnapshot VARCHAR(12) NULL,
    OriginAddressCiphertextSnapshot VARBINARY(1024) NULL,
    DestinationProvinceCodeSnapshot VARCHAR(12) NOT NULL,
    DestinationCityCodeSnapshot VARCHAR(12) NOT NULL,
    DestinationDistrictCodeSnapshot VARCHAR(12) NULL,
    DestinationAddressCiphertextSnapshot VARBINARY(1024) NULL,
    LoadingTimeTypeSnapshot TINYINT NOT NULL,
    LoadingStartAtSnapshot DATETIME2(3) NULL,
    LoadingEndAtSnapshot DATETIME2(3) NULL,
    RequiredVehicleTypeSnapshot TINYINT NULL,
    VehiclePlateNumberSnapshot NVARCHAR(20) NOT NULL,
    VehicleTypeSnapshot TINYINT NOT NULL,
    VehicleLengthSnapshot DECIMAL(5,2) NULL,
    VehicleLoadWeightSnapshot DECIMAL(10,3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightDeals_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightDeals_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_FreightDeals_No UNIQUE (DealNo),
    CONSTRAINT UQ_FreightDeals_Freight UNIQUE (FreightId),
    CONSTRAINT UQ_FreightDeals_Quotation UNIQUE (QuotationId),
    CONSTRAINT FK_FreightDeals_Freight FOREIGN KEY (FreightId) REFERENCES dbo.Freights(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDeals_Quotation FOREIGN KEY (QuotationId) REFERENCES dbo.Quotations(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDeals_Publisher FOREIGN KEY (PublisherUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDeals_Driver FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDeals_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDeals_CloseRequester FOREIGN KEY (CloseRequestedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightDeals_ClosedBy FOREIGN KEY (ClosedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_FreightDeals_Amount CHECK (DealAmount>0),
    CONSTRAINT CK_FreightDeals_Version CHECK (FreightVersion>=1),
    CONSTRAINT CK_FreightDeals_Status CHECK (DealStatus IN (1,2,3,4)),
    CONSTRAINT CK_FreightDeals_CloseFields CHECK (
      (DealStatus=1 AND CloseRequestedByUserId IS NULL AND CloseRequestedAt IS NULL AND CloseRequestReason IS NULL AND ClosedAt IS NULL AND ClosedByUserId IS NULL AND CloseReason IS NULL)
      OR
      (DealStatus=2 AND CloseRequestedByUserId IS NOT NULL AND CloseRequestedAt IS NOT NULL AND CloseRequestReason IS NOT NULL AND ClosedAt IS NULL AND ClosedByUserId IS NULL AND CloseReason IS NULL)
      OR
      (DealStatus IN (3,4) AND CloseRequestedByUserId IS NULL AND CloseRequestedAt IS NULL AND CloseRequestReason IS NULL AND ClosedAt IS NOT NULL AND ClosedByUserId IS NOT NULL AND CloseReason IS NOT NULL)
    ),
    CONSTRAINT CK_FreightDeals_SnapshotType CHECK (VehicleTypeSnapshot IN (1,2,3,4,5,6,7,8))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

