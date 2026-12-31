# DB13-23 FileRecords（文件记录表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

管理平台上传文件的元数据和内部存储定位。文件本体存储在本地或对象存储，数据库不保存二进制文件内容。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
FileNo | VARCHAR(32) | NO | 服务端生成 | 文件业务编号
OriginalFileName | NVARCHAR(255) | NO | 无 | 原始文件名
StoredFileName | NVARCHAR(255) | NO | 服务端生成 | 存储文件名
StorageProvider | TINYINT | NO | 无 | 1本地、2对象存储
StorageContainer | NVARCHAR(100) | NO | 无 | 存储容器/桶/逻辑根
StoragePath | NVARCHAR(400) | NO | 服务端生成 | 容器内对象路径
FileExtension | VARCHAR(20) | YES | NULL | 扩展名
ContentType | VARCHAR(150) | NO | 无 | 服务端检测的 MIME
FileSize | BIGINT | NO | 无 | 字节数
FileHash | BINARY(32) | YES | NULL | SHA-256 内容摘要
FileCategory | TINYINT | NO | 无 | 1头像、2身份证、3驾驶证、4从业资格证、5车辆证件为开放分类；6保险、7货源图片、8货源资料、9其他保留未开放（上传拒绝）
FileStatus | TINYINT | NO | 1 | 1正常、2已删除、3存储异常
UploadedByUserId | BIGINT | YES | NULL | 上传人，系统上传可空
UploadedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 上传时间
DeletedAt | DATETIME2(3) | YES | NULL | 删除时间
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：FileNo。
- FK：UploadedByUserId → Users(Id)，NO ACTION。
- UNIQUE：`(StorageProvider,StorageContainer,StoragePath)`。
- CHECK：StorageProvider IN (1,2)；FileCategory IN (1..9)；FileStatus IN (1,2,3)；FileSize>0。
- CHECK：FileStatus=2 时 DeletedAt 非空；非删除状态 DeletedAt 应为空（如采用恢复功能则另行调整）。
- FileHash BINARY(32)，可空，不全局唯一。

## 4. 索引设计

- UX：FileNo；存储定位唯一索引。
- IX：`(UploadedByUserId,UploadedAt)`；`(FileCategory,FileStatus)`。
- 存储定位索引需核对 SQL Server 索引键长度限制；必要时增加 StoragePathHash 并用服务端完整路径冲突校验。

## 5. 业务规则与状态说明

- StoredFileName、StorageContainer、StoragePath 由服务端生成，不信任客户端路径。
- 上传校验文件真实格式、内容、大小，不能只信任客户端 MIME。
- 默认私有访问；先校验业务权限，再生成短期访问 URL。
- 删除前检查头像、证件、货源附件等所有业务引用。
- FileHash 仅用于完整性/重复检测辅助，不设全局唯一。

### 5.1 已确认口径（2026-12-31 项目负责人确认）

- `FileCategory`：**1—5 为开放分类，6—9 保留未开放**，上传接口对 6—9 直接拒绝；证件细分由 `CertificateType` 表达。数据库 `CHECK (FileCategory IN (1..9))` 保持不变。
- `FileStatus = 3`：**存储异常**（枚举成员 `StorageError`，原名 `Archived` 已更名）；不提供「已归档」状态，`CHECK` 约束与取值不变。
- 上传校验顺序：分类开放判定 → 原始文件名归一化 → 操作人有效性 → 流式读取限长 → 魔数识别（JPEG/PNG/WebP/PDF）→ 分类白名单 → 声明 MIME 一致 → 扩展名匹配。
- 访问授权口径：上传者本人，或已启用后台角色（`PLATFORM_ADMIN` / `PLATFORM_AUDITOR`）。短期签名访问地址尚未实现，当前以已认证接口 + 每次权限校验返回内容替代。
- 删除前引用检查覆盖 `Users.AvatarFileId`、`DriverCertificates.FrontFileId/BackFileId`、`VehicleCertificates.FileId`、`FreightAttachments.FileId`；删除为逻辑删除（`FileStatus = 2` 并写 `DeletedAt`）。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.FileRecords (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FileRecords PRIMARY KEY,
    FileNo VARCHAR(32) NOT NULL,
    OriginalFileName NVARCHAR(255) NOT NULL,
    StoredFileName NVARCHAR(255) NOT NULL,
    StorageProvider TINYINT NOT NULL,
    StorageContainer NVARCHAR(100) NOT NULL,
    StoragePath NVARCHAR(400) NOT NULL,
    FileExtension VARCHAR(20) NULL,
    ContentType VARCHAR(150) NOT NULL,
    FileSize BIGINT NOT NULL,
    FileHash BINARY(32) NULL,
    FileCategory TINYINT NOT NULL,
    FileStatus TINYINT NOT NULL CONSTRAINT DF_FileRecords_Status DEFAULT (1),
    UploadedByUserId BIGINT NULL,
    UploadedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FileRecords_UploadedAt DEFAULT (SYSUTCDATETIME()),
    DeletedAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FileRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_FileRecords_No UNIQUE (FileNo),
    CONSTRAINT UQ_FileRecords_StorageLocation UNIQUE (StorageProvider,StorageContainer,StoragePath),
    CONSTRAINT FK_FileRecords_Uploader FOREIGN KEY (UploadedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_FileRecords_Provider CHECK (StorageProvider IN (1,2)),
    CONSTRAINT CK_FileRecords_Size CHECK (FileSize>0),
    CONSTRAINT CK_FileRecords_Category CHECK (FileCategory IN (1,2,3,4,5,6,7,8,9)),
    CONSTRAINT CK_FileRecords_Status CHECK (FileStatus IN (1,2,3)),
    CONSTRAINT CK_FileRecords_DeletedAt CHECK ((FileStatus=2 AND DeletedAt IS NOT NULL) OR (FileStatus<>2 AND DeletedAt IS NULL))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。

