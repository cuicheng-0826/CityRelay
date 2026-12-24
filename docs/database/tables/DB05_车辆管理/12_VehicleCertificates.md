# DB05-12 VehicleCertificates（车辆证件表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存车辆登记、行驶、适用运输资质及保险凭证的版本化信息。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
CertificateNo | VARCHAR(32) | NO | 服务端生成 | 证件记录编号
VehicleId | BIGINT | NO | 无 | 车辆
CertificateType | TINYINT | NO | 无 | 1登记证书、2行驶证、3适用道路运输证、4适用保险凭证
CertificateNumberCiphertext | VARBINARY(512) | YES | NULL | 证件号码密文
CertificateNumberHash | BINARY(32) | YES | NULL | HMAC 摘要
FileId | BIGINT | YES | NULL | 证件文件
IssueDate | DATE | YES | NULL | 签发日期
ExpiryDate | DATE | YES | NULL | 到期日期
IsCurrent | BIT | NO | 0 | 当前版本
CertificateStatus | TINYINT | NO | 1 | 1待审核、2通过、3拒绝、4过期、5作废
AuditedByUserId | BIGINT | YES | NULL | 审核人
AuditedAt | DATETIME2(3) | YES | NULL | 审核时间
AuditRemark | NVARCHAR(500) | YES | NULL | 审核意见
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：CertificateNo。
- FK：VehicleId → Vehicles；FileId → FileRecords；AuditedByUserId → Users，NO ACTION。
- 过滤唯一索引：`(VehicleId,CertificateType) WHERE IsCurrent=1`。
- CHECK：CertificateType IN (1,2,3,4)；CertificateStatus IN (1,2,3,4,5)；密文与摘要同空同非空；日期范围合法。

## 4. 索引设计

- UX：CertificateNo；过滤 UX：当前版本。
- IX：`(VehicleId,CertificateType,CertificateStatus)`。

## 5. 业务规则与状态说明

- 证件换发新增版本。
- 只有审核通过的版本可以成为 IsCurrent=1。
- 报价提交和接受时按业务需要检查有效证件及有效期。
- 3、4 类证件按适用车辆/业务规则启用，不强制所有车辆都上传。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.VehicleCertificates (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_VehicleCertificates PRIMARY KEY,
    CertificateNo VARCHAR(32) NOT NULL,
    VehicleId BIGINT NOT NULL,
    CertificateType TINYINT NOT NULL,
    CertificateNumberCiphertext VARBINARY(512) NULL,
    CertificateNumberHash BINARY(32) NULL,
    FileId BIGINT NULL,
    IssueDate DATE NULL,
    ExpiryDate DATE NULL,
    IsCurrent BIT NOT NULL CONSTRAINT DF_VehicleCertificates_IsCurrent DEFAULT (0),
    CertificateStatus TINYINT NOT NULL CONSTRAINT DF_VehicleCertificates_Status DEFAULT (1),
    AuditedByUserId BIGINT NULL,
    AuditedAt DATETIME2(3) NULL,
    AuditRemark NVARCHAR(500) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_VehicleCertificates_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_VehicleCertificates_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_VehicleCertificates_No UNIQUE (CertificateNo),
    CONSTRAINT FK_VehicleCertificates_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_VehicleCertificates_File FOREIGN KEY (FileId) REFERENCES dbo.FileRecords(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_VehicleCertificates_Auditor FOREIGN KEY (AuditedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_VehicleCertificates_Type CHECK (CertificateType IN (1,2,3,4)),
    CONSTRAINT CK_VehicleCertificates_Status CHECK (CertificateStatus IN (1,2,3,4,5)),
    CONSTRAINT CK_VehicleCertificates_NumberPair CHECK ((CertificateNumberCiphertext IS NULL AND CertificateNumberHash IS NULL) OR (CertificateNumberCiphertext IS NOT NULL AND CertificateNumberHash IS NOT NULL)),
    CONSTRAINT CK_VehicleCertificates_Dates CHECK (IssueDate IS NULL OR ExpiryDate IS NULL OR ExpiryDate>=IssueDate)
);
CREATE UNIQUE INDEX UX_VehicleCertificates_Current ON dbo.VehicleCertificates(VehicleId,CertificateType) WHERE IsCurrent=1;
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

