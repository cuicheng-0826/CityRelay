# DB06-15 Freights（货源主表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core
- 现行结构变更（2027-01-01 经项目负责人批准，`freight-publishing-adjust`）：`CargoType` 由 `TINYINT NULL` 调整为 `NVARCHAR(50) NULL`，保存选填的货物类型文本（允许为空，字段名不变）；其余列与约束不变，`R3.1` 建库脚本未修改，EF 迁移见 `20261231170712_ChangeFreightCargoTypeToText`。

## 1. 表用途与边界

保存个人货主发布的货源信息，是货源检索、报价和成交的业务主表。货源信息只服务信息撮合，不包含运输履约状态。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
FreightNo | VARCHAR(32) | NO | 服务端生成 | 货源业务编号
PublisherUserId | BIGINT | NO | 无 | 发布货主
FreightTitle | NVARCHAR(100) | NO | 无 | 货源标题
CargoName | NVARCHAR(100) | NO | 无 | 货物名称
CargoDescription | NVARCHAR(1000) | YES | NULL | 货物描述
CargoType | NVARCHAR(50) | YES | NULL | 货物类型（选填文本，最长 50 字符；2027-01-01 经批准由 TINYINT 调整为文本）
Weight | DECIMAL(10,3) | YES | NULL | 重量
WeightUnit | TINYINT | YES | NULL | 重量单位
Volume | DECIMAL(10,3) | YES | NULL | 体积
VolumeUnit | TINYINT | YES | NULL | 体积单位
Quantity | DECIMAL(10,3) | YES | NULL | 件数/数量
QuantityUnit | TINYINT | YES | NULL | 数量单位
OriginProvinceCode | VARCHAR(12) | NO | 无 | 起点省编码
OriginCityCode | VARCHAR(12) | NO | 无 | 起点市编码
OriginDistrictCode | VARCHAR(12) | YES | NULL | 起点区县编码
OriginAddressCiphertext | VARBINARY(1024) | YES | NULL | 起点详细地址密文
DestinationProvinceCode | VARCHAR(12) | NO | 无 | 终点省编码
DestinationCityCode | VARCHAR(12) | NO | 无 | 终点市编码
DestinationDistrictCode | VARCHAR(12) | YES | NULL | 终点区县编码
DestinationAddressCiphertext | VARBINARY(1024) | YES | NULL | 终点详细地址密文
LoadingContactName | NVARCHAR(50) | YES | NULL | 装货联系人
LoadingContactPhoneCiphertext | VARBINARY(512) | YES | NULL | 装货电话密文
UnloadingContactName | NVARCHAR(50) | YES | NULL | 卸货联系人
UnloadingContactPhoneCiphertext | VARBINARY(512) | YES | NULL | 卸货电话密文
LoadingTimeType | TINYINT | NO | 无 | 1指定时间段、2可协商、3尽快
LoadingStartAt | DATETIME2(3) | YES | NULL | 装货开始时间
LoadingEndAt | DATETIME2(3) | YES | NULL | 装货结束时间
RequiredVehicleType | TINYINT | YES | NULL | 车型要求，枚举同 Vehicles
RequiredVehicleLength | DECIMAL(5,2) | YES | NULL | 最低/要求车长（米）
RequiredLoadWeight | DECIMAL(10,3) | YES | NULL | 要求载重
PricingType | TINYINT | NO | 无 | 1固定价、2自由报价、3固定价可议价
ExpectedPrice | DECIMAL(18,2) | YES | NULL | 预期价格
CurrencyCode | CHAR(3) | NO | 'CNY' | 币种
VisibilityType | TINYINT | NO | 1 | 1公开、2指定司机、3公开且指定司机优先
FreightStatus | TINYINT | NO | 1 | 1草稿、2待审核、3招募中、4暂停、5下架、6过期、7成交
AuditStatus | TINYINT | NO | 1 | 1未提交、2待审核、3通过、4拒绝
FreightVersion | INT | NO | 1 | 业务版本
LastAuditRemark | NVARCHAR(500) | YES | NULL | 最近审核意见
LastAuditedByUserId | BIGINT | YES | NULL | 最近审核人
LastAuditedAt | DATETIME2(3) | YES | NULL | 最近审核时间
PublishedAt | DATETIME2(3) | YES | NULL | 首次发布/进入招募时间
ExpiresAt | DATETIME2(3) | YES | NULL | 货源有效截止时间
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：FreightNo。
- FK：PublisherUserId、LastAuditedByUserId → Users，NO ACTION。
- CHECK：LoadingTimeType IN (1,2,3)；PricingType IN (1,2,3)；VisibilityType IN (1,2,3)；FreightStatus IN (1..7)；AuditStatus IN (1..4)；FreightVersion>=1。
- CHECK：重量/单位、体积/单位、数量/单位各自同空同非空，数值非空时 >0。
- CHECK：指定时间段要求开始/结束均非空且结束>=开始；可协商/尽快要求时间均空。
- CHECK：固定价/固定价可议价 ExpectedPrice>0；自由报价 ExpectedPrice IS NULL。
- 车型 IN (1..8)，要求长度/载重非空时 >0。

## 4. 索引设计

- UX：FreightNo。
- IX：`(FreightStatus,AuditStatus,PublishedAt)`；`(PublisherUserId,CreatedAt)`。
- 地域检索索引按产品查询条件评估，例如 `(FreightStatus,OriginProvinceCode,OriginCityCode,DestinationProvinceCode,DestinationCityCode)`。
- 不索引详细地址密文或长描述。

## 5. 业务规则与状态说明

- 只有审核通过且状态为招募中的货源可供司机报价。
- VisibilityType=1 不允许目标名单；=2 必须至少一条 FreightTargets；=3 公开可见并可维护优先名单。跨表规则由服务事务保证。
- 关键条件变化递增 FreightVersion；旧版本未完成报价同事务失效并写报价历史。
- 成交后禁止修改影响成交条件字段。
- 联系电话与详细地址加密；是否向司机展示由撮合阶段权限规则决定。
- 货源过期判断基于 ExpiresAt UTC；后台任务可更新状态，但不得把过期货源误当作已下架。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Freights (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Freights PRIMARY KEY,
    FreightNo VARCHAR(32) NOT NULL,
    PublisherUserId BIGINT NOT NULL,
    FreightTitle NVARCHAR(100) NOT NULL,
    CargoName NVARCHAR(100) NOT NULL,
    CargoDescription NVARCHAR(1000) NULL,
    CargoType NVARCHAR(50) NULL,
    Weight DECIMAL(10,3) NULL, WeightUnit TINYINT NULL,
    Volume DECIMAL(10,3) NULL, VolumeUnit TINYINT NULL,
    Quantity DECIMAL(10,3) NULL, QuantityUnit TINYINT NULL,
    OriginProvinceCode VARCHAR(12) NOT NULL,
    OriginCityCode VARCHAR(12) NOT NULL,
    OriginDistrictCode VARCHAR(12) NULL,
    OriginAddressCiphertext VARBINARY(1024) NULL,
    DestinationProvinceCode VARCHAR(12) NOT NULL,
    DestinationCityCode VARCHAR(12) NOT NULL,
    DestinationDistrictCode VARCHAR(12) NULL,
    DestinationAddressCiphertext VARBINARY(1024) NULL,
    LoadingContactName NVARCHAR(50) NULL,
    LoadingContactPhoneCiphertext VARBINARY(512) NULL,
    UnloadingContactName NVARCHAR(50) NULL,
    UnloadingContactPhoneCiphertext VARBINARY(512) NULL,
    LoadingTimeType TINYINT NOT NULL,
    LoadingStartAt DATETIME2(3) NULL,
    LoadingEndAt DATETIME2(3) NULL,
    RequiredVehicleType TINYINT NULL,
    RequiredVehicleLength DECIMAL(5,2) NULL,
    RequiredLoadWeight DECIMAL(10,3) NULL,
    PricingType TINYINT NOT NULL,
    ExpectedPrice DECIMAL(18,2) NULL,
    CurrencyCode CHAR(3) NOT NULL CONSTRAINT DF_Freights_Currency DEFAULT ('CNY'),
    VisibilityType TINYINT NOT NULL CONSTRAINT DF_Freights_Visibility DEFAULT (1),
    FreightStatus TINYINT NOT NULL CONSTRAINT DF_Freights_Status DEFAULT (1),
    AuditStatus TINYINT NOT NULL CONSTRAINT DF_Freights_AuditStatus DEFAULT (1),
    FreightVersion INT NOT NULL CONSTRAINT DF_Freights_Version DEFAULT (1),
    LastAuditRemark NVARCHAR(500) NULL,
    LastAuditedByUserId BIGINT NULL,
    LastAuditedAt DATETIME2(3) NULL,
    PublishedAt DATETIME2(3) NULL,
    ExpiresAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Freights_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Freights_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_Freights_No UNIQUE (FreightNo),
    CONSTRAINT FK_Freights_Publisher FOREIGN KEY (PublisherUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_Freights_Auditor FOREIGN KEY (LastAuditedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_Freights_LoadTimeType CHECK (LoadingTimeType IN (1,2,3)),
    CONSTRAINT CK_Freights_LoadTime CHECK ((LoadingTimeType=1 AND LoadingStartAt IS NOT NULL AND LoadingEndAt IS NOT NULL AND LoadingEndAt>=LoadingStartAt) OR (LoadingTimeType IN (2,3) AND LoadingStartAt IS NULL AND LoadingEndAt IS NULL)),
    CONSTRAINT CK_Freights_Pricing CHECK ((PricingType IN (1,3) AND ExpectedPrice>0) OR (PricingType=2 AND ExpectedPrice IS NULL)),
    CONSTRAINT CK_Freights_Visibility CHECK (VisibilityType IN (1,2,3)),
    CONSTRAINT CK_Freights_Status CHECK (FreightStatus IN (1,2,3,4,5,6,7)),
    CONSTRAINT CK_Freights_AuditStatus CHECK (AuditStatus IN (1,2,3,4)),
    CONSTRAINT CK_Freights_Version CHECK (FreightVersion>=1),
    CONSTRAINT CK_Freights_WeightPair CHECK ((Weight IS NULL AND WeightUnit IS NULL) OR (Weight>0 AND WeightUnit IS NOT NULL)),
    CONSTRAINT CK_Freights_VolumePair CHECK ((Volume IS NULL AND VolumeUnit IS NULL) OR (Volume>0 AND VolumeUnit IS NOT NULL)),
    CONSTRAINT CK_Freights_QuantityPair CHECK ((Quantity IS NULL AND QuantityUnit IS NULL) OR (Quantity>0 AND QuantityUnit IS NOT NULL)),
    CONSTRAINT CK_Freights_VehicleRequirements CHECK ((RequiredVehicleType IS NULL OR RequiredVehicleType IN (1,2,3,4,5,6,7,8)) AND (RequiredVehicleLength IS NULL OR RequiredVehicleLength>0) AND (RequiredLoadWeight IS NULL OR RequiredLoadWeight>0))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

