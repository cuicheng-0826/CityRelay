# DB04-09 DriverCertificates（司机证件表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存司机身份、驾驶资格等证件的版本化记录。证件换发新增记录，不覆盖旧版本。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
CertificateNo | VARCHAR(32) | NO | 服务端生成 | 证件记录编号
DriverId | BIGINT | NO | 无 | 司机
CertificateType | TINYINT | NO | 无 | 1身份证、2驾驶证、3适用时从业资格证
CertificateNumberCiphertext | VARBINARY(512) | YES | NULL | 证件号码密文
CertificateNumberHash | BINARY(32) | YES | NULL | 证件号 HMAC 摘要
FrontFileId | BIGINT | YES | NULL | 正面文件
BackFileId | BIGINT | YES | NULL | 反面文件
IssueDate | DATE | YES | NULL | 签发日期
ExpiryDate | DATE | YES | NULL | 到期日期
IsCurrent | BIT | NO | 0 | 是否当前版本
CertificateStatus | TINYINT | NO | 1 | 1待审核、2通过、3拒绝、4过期、5作废
AuditedByUserId | BIGINT | YES | NULL | 审核人
AuditedAt | DATETIME2(3) | YES | NULL | 审核时间
AuditRemark | NVARCHAR(500) | YES | NULL | 审核意见
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；FK：DriverId → Drivers；FrontFileId/BackFileId → FileRecords；AuditedByUserId → Users，均 NO ACTION。
- UNIQUE：CertificateNo。
- 过滤唯一索引：`(DriverId,CertificateType) WHERE IsCurrent=1`。
- CHECK：CertificateType IN (1,2,3)；CertificateStatus IN (1,2,3,4,5)；密文与摘要同空同非空；ExpiryDate 不早于 IssueDate（均非空时）。
- 当前版本必须审核通过；通过 IsCurrent 与 CertificateStatus 的一致性由审核事务保证。

## 4. 索引设计

- UX：CertificateNo；过滤 UX：DriverId+CertificateType 当前版本。
- IX：`(DriverId,CertificateType,CertificateStatus)`。

## 5. 业务规则与状态说明

- 新证件先以 IsCurrent=0、待审核状态插入。
- 审核通过时锁定同司机同类型证件，旧当前版本置 0，新版本置 1 且状态通过，同事务完成。
- 证件号加密；HMAC 用于查重；文件默认私有。
- 证件到期后不得作为报价资格依据；到期状态可按查询时判断或由后台任务更新，但必须统一规则。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.DriverCertificates (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DriverCertificates PRIMARY KEY,
    CertificateNo VARCHAR(32) NOT NULL,
    DriverId BIGINT NOT NULL,
    CertificateType TINYINT NOT NULL,
    CertificateNumberCiphertext VARBINARY(512) NULL,
    CertificateNumberHash BINARY(32) NULL,
    FrontFileId BIGINT NULL,
    BackFileId BIGINT NULL,
    IssueDate DATE NULL,
    ExpiryDate DATE NULL,
    IsCurrent BIT NOT NULL CONSTRAINT DF_DriverCertificates_IsCurrent DEFAULT (0),
    CertificateStatus TINYINT NOT NULL CONSTRAINT DF_DriverCertificates_Status DEFAULT (1),
    AuditedByUserId BIGINT NULL,
    AuditedAt DATETIME2(3) NULL,
    AuditRemark NVARCHAR(500) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_DriverCertificates_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_DriverCertificates_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_DriverCertificates_No UNIQUE (CertificateNo),
    CONSTRAINT FK_DriverCertificates_Driver FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverCertificates_FrontFile FOREIGN KEY (FrontFileId) REFERENCES dbo.FileRecords(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverCertificates_BackFile FOREIGN KEY (BackFileId) REFERENCES dbo.FileRecords(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_DriverCertificates_Auditor FOREIGN KEY (AuditedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_DriverCertificates_Type CHECK (CertificateType IN (1,2,3)),
    CONSTRAINT CK_DriverCertificates_Status CHECK (CertificateStatus IN (1,2,3,4,5)),
    CONSTRAINT CK_DriverCertificates_NumberPair CHECK ((CertificateNumberCiphertext IS NULL AND CertificateNumberHash IS NULL) OR (CertificateNumberCiphertext IS NOT NULL AND CertificateNumberHash IS NOT NULL)),
    CONSTRAINT CK_DriverCertificates_Dates CHECK (IssueDate IS NULL OR ExpiryDate IS NULL OR ExpiryDate >= IssueDate)
);
CREATE UNIQUE INDEX UX_DriverCertificates_Current ON dbo.DriverCertificates(DriverId,CertificateType) WHERE IsCurrent=1;
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

