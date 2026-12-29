/*
城际物流平台 V1.0
SQL Server 完整建库脚本
版本：R3.1
依据：DB01–DB13 全库第三轮统一复核基线 R3.0 + 25 张单表设计 R3.0

目标环境：SQL Server 2019+
执行方式：在目标数据库中以具备建表/建索引/建约束权限的账号执行。
注意：
1. 本脚本面向全新空库，不是升级/迁移脚本；不要直接在已有业务库重复执行。
2. 所有时间按 UTC 写入；UpdatedAt 的 UPDATE 维护由 EF Core 应用层负责。
3. 跨表业务规则、时间区间不重叠、状态机、事务原子性仍需服务层实现。
4. 本脚本已于 2026-12-29 在 SQL Server 2025 隔离测试库实际执行并通过建库后结构核验；上线前仍需在目标环境复验并通过集成测试。
5. 外键统一 ON DELETE NO ACTION；历史表不级联删除。
6. 脚本强制 QUOTED_IDENTIFIER/ANSI_NULLS 为 ON：过滤唯一索引依赖该设置，
   部分客户端（如 sqlcmd/ODBC 默认 QUOTED_IDENTIFIER OFF）否则会在建索引时报错。
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

BEGIN TRY
    BEGIN TRANSACTION;


    /* ============================================================
       01_Users.md
       ============================================================ */

    CREATE TABLE dbo.Users (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        UserNo VARCHAR(32) NOT NULL,
        Nickname NVARCHAR(50) NOT NULL,
        AvatarFileId BIGINT NULL,
        UserStatus TINYINT NOT NULL CONSTRAINT DF_Users_UserStatus DEFAULT (1),
        LastLoginAt DATETIME2(3) NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_Users_UserNo UNIQUE (UserNo),
        CONSTRAINT CK_Users_UserStatus CHECK (UserStatus IN (1,2,3))
    );


    /* ============================================================
       04_Roles.md
       ============================================================ */

    CREATE TABLE dbo.Roles (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        RoleCode VARCHAR(50) NOT NULL,
        RoleName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsSystem BIT NOT NULL CONSTRAINT DF_Roles_IsSystem DEFAULT (0),
        IsEnabled BIT NOT NULL CONSTRAINT DF_Roles_IsEnabled DEFAULT (1),
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Roles_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_Roles_RoleCode UNIQUE (RoleCode)
    );


    /* ============================================================
       05_Permissions.md
       ============================================================ */

    CREATE TABLE dbo.Permissions (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
        PermissionCode VARCHAR(100) NOT NULL,
        PermissionName NVARCHAR(100) NOT NULL,
        ModuleCode VARCHAR(50) NOT NULL,
        Description NVARCHAR(500) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_Permissions_IsEnabled DEFAULT (1),
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Permissions_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_Permissions_Code UNIQUE (PermissionCode)
    );
    CREATE INDEX IX_Permissions_Module_Enabled ON dbo.Permissions(ModuleCode,IsEnabled);


    /* ============================================================
       23_FileRecords.md
       ============================================================ */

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


    /* ============================================================
       08_Drivers.md
       ============================================================ */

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


    /* ============================================================
       11_Vehicles.md
       ============================================================ */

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


    /* ============================================================
       15_Freights.md
       ============================================================ */

    CREATE TABLE dbo.Freights (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Freights PRIMARY KEY,
        FreightNo VARCHAR(32) NOT NULL,
        PublisherUserId BIGINT NOT NULL,
        FreightTitle NVARCHAR(100) NOT NULL,
        CargoName NVARCHAR(100) NOT NULL,
        CargoDescription NVARCHAR(1000) NULL,
        CargoType TINYINT NULL,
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
        CONSTRAINT UQ_Freights_DealMatch UNIQUE (Id,PublisherUserId,FreightVersion),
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


    /* ============================================================
       02_UserIdentities.md
       ============================================================ */

    CREATE TABLE dbo.UserIdentities (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserIdentities PRIMARY KEY,
        UserId BIGINT NOT NULL,
        ProviderCode VARCHAR(32) NOT NULL,
        ProviderAppScope VARCHAR(64) NOT NULL,
        IdentityValueCiphertext VARBINARY(512) NULL,
        IdentityValueHash BINARY(32) NOT NULL,
        IsVerified BIT NOT NULL CONSTRAINT DF_UserIdentities_IsVerified DEFAULT (0),
        VerifiedAt DATETIME2(3) NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserIdentities_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserIdentities_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_UserIdentities_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT UQ_UserIdentities_ProviderScopeHash UNIQUE (ProviderCode,ProviderAppScope,IdentityValueHash),
        CONSTRAINT CK_UserIdentities_Verified CHECK ((IsVerified=0 AND VerifiedAt IS NULL) OR (IsVerified=1 AND VerifiedAt IS NOT NULL))
    );
    CREATE INDEX IX_UserIdentities_UserId_ProviderCode ON dbo.UserIdentities(UserId,ProviderCode);


    /* ============================================================
       03_UserSessions.md
       ============================================================ */

    CREATE TABLE dbo.UserSessions (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserSessions PRIMARY KEY,
        SessionNo VARCHAR(32) NOT NULL,
        UserId BIGINT NOT NULL,
        RefreshTokenHash BINARY(32) NOT NULL,
        ExpiresAt DATETIME2(3) NOT NULL,
        RevokedAt DATETIME2(3) NULL,
        ReplacedBySessionId BIGINT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserSessions_CreatedAt DEFAULT (SYSUTCDATETIME()),
        LastUsedAt DATETIME2(3) NULL,
        ClientIp VARCHAR(45) NULL,
        UserAgent NVARCHAR(512) NULL,
        CONSTRAINT FK_UserSessions_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_UserSessions_Replaced FOREIGN KEY (ReplacedBySessionId) REFERENCES dbo.UserSessions(Id) ON DELETE NO ACTION,
        CONSTRAINT UQ_UserSessions_SessionNo UNIQUE (SessionNo),
        CONSTRAINT UQ_UserSessions_TokenHash UNIQUE (RefreshTokenHash),
        CONSTRAINT CK_UserSessions_Expiry CHECK (ExpiresAt > CreatedAt),
        CONSTRAINT CK_UserSessions_NotSelf CHECK (ReplacedBySessionId IS NULL OR ReplacedBySessionId <> Id)
    );
    CREATE UNIQUE INDEX UX_UserSessions_ReplacedBy ON dbo.UserSessions(ReplacedBySessionId) WHERE ReplacedBySessionId IS NOT NULL;


    /* ============================================================
       06_UserRoles.md
       ============================================================ */

    CREATE TABLE dbo.UserRoles (
        UserId BIGINT NOT NULL,
        RoleId BIGINT NOT NULL,
        AssignedByUserId BIGINT NULL,
        AssignedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserRoles_AssignedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_UserRoles PRIMARY KEY (UserId,RoleId),
        CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_UserRoles_AssignedBy FOREIGN KEY (AssignedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
    );
    CREATE INDEX IX_UserRoles_RoleId_UserId ON dbo.UserRoles(RoleId,UserId);


    /* ============================================================
       07_RolePermissions.md
       ============================================================ */

    CREATE TABLE dbo.RolePermissions (
        RoleId BIGINT NOT NULL,
        PermissionId BIGINT NOT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_RolePermissions_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId,PermissionId),
        CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.Permissions(Id) ON DELETE NO ACTION
    );
    CREATE INDEX IX_RolePermissions_PermissionId_RoleId ON dbo.RolePermissions(PermissionId,RoleId);


    /* ============================================================
       09_DriverCertificates.md
       ============================================================ */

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


    /* ============================================================
       10_DriverAuditRecords.md
       ============================================================ */

    CREATE TABLE dbo.DriverAuditRecords (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DriverAuditRecords PRIMARY KEY,
        AuditRecordNo VARCHAR(32) NOT NULL,
        DriverId BIGINT NOT NULL,
        AuditAction TINYINT NOT NULL,
        PreviousAuditStatus TINYINT NULL,
        CurrentAuditStatus TINYINT NOT NULL,
        AuditRemark NVARCHAR(500) NULL,
        OperatorUserId BIGINT NULL,
        OperatorType TINYINT NOT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_DriverAuditRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_DriverAuditRecords_No UNIQUE (AuditRecordNo),
        CONSTRAINT FK_DriverAuditRecords_Driver FOREIGN KEY (DriverId) REFERENCES dbo.Drivers(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_DriverAuditRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_DriverAuditRecords_Action CHECK (AuditAction IN (1,2,3,4)),
        CONSTRAINT CK_DriverAuditRecords_Status CHECK ((PreviousAuditStatus IS NULL OR PreviousAuditStatus IN (1,2,3,4)) AND CurrentAuditStatus IN (1,2,3,4)),
        CONSTRAINT CK_DriverAuditRecords_Operator CHECK (OperatorType IN (1,2,3))
    );


    /* ============================================================
       12_VehicleCertificates.md
       ============================================================ */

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


    /* ============================================================
       13_DriverVehicles.md
       ============================================================ */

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


    /* ============================================================
       14_VehicleAuditRecords.md
       ============================================================ */

    CREATE TABLE dbo.VehicleAuditRecords (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_VehicleAuditRecords PRIMARY KEY,
        AuditRecordNo VARCHAR(32) NOT NULL,
        VehicleId BIGINT NOT NULL,
        AuditAction TINYINT NOT NULL,
        PreviousAuditStatus TINYINT NULL,
        CurrentAuditStatus TINYINT NOT NULL,
        AuditRemark NVARCHAR(500) NULL,
        OperatorUserId BIGINT NULL,
        OperatorType TINYINT NOT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_VehicleAuditRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_VehicleAuditRecords_No UNIQUE (AuditRecordNo),
        CONSTRAINT FK_VehicleAuditRecords_Vehicle FOREIGN KEY (VehicleId) REFERENCES dbo.Vehicles(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_VehicleAuditRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_VehicleAuditRecords_Action CHECK (AuditAction IN (1,2,3,4)),
        CONSTRAINT CK_VehicleAuditRecords_Status CHECK ((PreviousAuditStatus IS NULL OR PreviousAuditStatus IN (1,2,3,4)) AND CurrentAuditStatus IN (1,2,3,4)),
        CONSTRAINT CK_VehicleAuditRecords_Operator CHECK (OperatorType IN (1,2,3))
    );


    /* ============================================================
       16_FreightTargets.md
       ============================================================ */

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


    /* ============================================================
       17_FreightAttachments.md
       ============================================================ */

    CREATE TABLE dbo.FreightAttachments (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightAttachments PRIMARY KEY,
        FreightId BIGINT NOT NULL,
        FileId BIGINT NOT NULL,
        AttachmentType TINYINT NOT NULL,
        SortOrder INT NOT NULL CONSTRAINT DF_FreightAttachments_SortOrder DEFAULT (0),
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightAttachments_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_FreightAttachments_Freight FOREIGN KEY (FreightId) REFERENCES dbo.Freights(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_FreightAttachments_File FOREIGN KEY (FileId) REFERENCES dbo.FileRecords(Id) ON DELETE NO ACTION,
        CONSTRAINT UQ_FreightAttachments_Freight_File UNIQUE (FreightId,FileId),
        CONSTRAINT CK_FreightAttachments_Type CHECK (AttachmentType IN (1,2)),
        CONSTRAINT CK_FreightAttachments_Sort CHECK (SortOrder>=0)
    );
    CREATE INDEX IX_FreightAttachments_Freight_Type_Sort ON dbo.FreightAttachments(FreightId,AttachmentType,SortOrder);
    CREATE INDEX IX_FreightAttachments_FileId ON dbo.FreightAttachments(FileId);


    /* ============================================================
       18_FreightAuditRecords.md
       ============================================================ */

    CREATE TABLE dbo.FreightAuditRecords (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightAuditRecords PRIMARY KEY,
        AuditRecordNo VARCHAR(32) NOT NULL,
        FreightId BIGINT NOT NULL,
        FreightVersion INT NOT NULL,
        AuditAction TINYINT NOT NULL,
        PreviousAuditStatus TINYINT NULL,
        CurrentAuditStatus TINYINT NOT NULL,
        AuditRemark NVARCHAR(500) NULL,
        OperatorUserId BIGINT NULL,
        OperatorType TINYINT NOT NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightAuditRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_FreightAuditRecords_No UNIQUE (AuditRecordNo),
        CONSTRAINT FK_FreightAuditRecords_Freight FOREIGN KEY (FreightId) REFERENCES dbo.Freights(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_FreightAuditRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_FreightAuditRecords_Version CHECK (FreightVersion>=1),
        CONSTRAINT CK_FreightAuditRecords_Action CHECK (AuditAction IN (1,2,3,4)),
        CONSTRAINT CK_FreightAuditRecords_Status CHECK ((PreviousAuditStatus IS NULL OR PreviousAuditStatus IN (1,2,3,4)) AND CurrentAuditStatus IN (1,2,3,4)),
        CONSTRAINT CK_FreightAuditRecords_Operator CHECK (OperatorType IN (1,2,3))
    );
    CREATE INDEX IX_FreightAuditRecords_Freight_Version_Time ON dbo.FreightAuditRecords(FreightId,FreightVersion,CreatedAt);


    /* ============================================================
       19_Quotations.md
       ============================================================ */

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


    /* ============================================================
       20_QuotationRecords.md
       ============================================================ */

    CREATE TABLE dbo.QuotationRecords (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuotationRecords PRIMARY KEY,
        RecordNo VARCHAR(32) NOT NULL,
        QuotationId BIGINT NOT NULL,
        SequenceNumber INT NOT NULL,
        FreightVersion INT NOT NULL,
        ActionType TINYINT NOT NULL,
        PreviousAmount DECIMAL(18,2) NULL,
        CurrentAmount DECIMAL(18,2) NULL,
        PreviousStatus TINYINT NULL,
        CurrentStatus TINYINT NULL,
        OperatorUserId BIGINT NULL,
        OperatorType TINYINT NOT NULL,
        Remark NVARCHAR(500) NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_QuotationRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_QuotationRecords_No UNIQUE (RecordNo),
        CONSTRAINT UQ_QuotationRecords_Sequence UNIQUE (QuotationId,SequenceNumber),
        CONSTRAINT FK_QuotationRecords_Quotation FOREIGN KEY (QuotationId) REFERENCES dbo.Quotations(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_QuotationRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_QuotationRecords_Sequence CHECK (SequenceNumber>=1),
        CONSTRAINT CK_QuotationRecords_Version CHECK (FreightVersion>=1),
        CONSTRAINT CK_QuotationRecords_Action CHECK (ActionType IN (1,2,3,4,5,6,7,8,9,10)),
        CONSTRAINT CK_QuotationRecords_Operator CHECK (OperatorType IN (1,2,3,4)),
        CONSTRAINT CK_QuotationRecords_Amounts CHECK ((PreviousAmount IS NULL OR PreviousAmount>0) AND (CurrentAmount IS NULL OR CurrentAmount>0))
    );
    CREATE INDEX IX_QuotationRecords_Quotation_Time ON dbo.QuotationRecords(QuotationId,CreatedAt);


    /* ============================================================
       21_FreightDeals.md
       ============================================================ */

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


    /* ============================================================
       22_FreightDealRecords.md
       ============================================================ */

    CREATE TABLE dbo.FreightDealRecords (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightDealRecords PRIMARY KEY,
        RecordNo VARCHAR(32) NOT NULL,
        DealId BIGINT NOT NULL,
        SequenceNumber INT NOT NULL,
        ActionType TINYINT NOT NULL,
        PreviousDealStatus TINYINT NULL,
        CurrentDealStatus TINYINT NOT NULL,
        OperatorUserId BIGINT NULL,
        OperatorType TINYINT NOT NULL,
        Reason NVARCHAR(500) NULL,
        Remark NVARCHAR(500) NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightDealRecords_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_FreightDealRecords_No UNIQUE (RecordNo),
        CONSTRAINT UQ_FreightDealRecords_Sequence UNIQUE (DealId,SequenceNumber),
        CONSTRAINT FK_FreightDealRecords_Deal FOREIGN KEY (DealId) REFERENCES dbo.FreightDeals(Id) ON DELETE NO ACTION,
        CONSTRAINT FK_FreightDealRecords_Operator FOREIGN KEY (OperatorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_FreightDealRecords_Sequence CHECK (SequenceNumber>=1),
        CONSTRAINT CK_FreightDealRecords_Action CHECK (ActionType IN (1,2,3,4,5)),
        CONSTRAINT CK_FreightDealRecords_Status CHECK ((PreviousDealStatus IS NULL OR PreviousDealStatus IN (1,2,3,4)) AND CurrentDealStatus IN (1,2,3,4)),
        CONSTRAINT CK_FreightDealRecords_Operator CHECK (OperatorType IN (1,2,3,4))
    );
    CREATE INDEX IX_FreightDealRecords_Deal_Time ON dbo.FreightDealRecords(DealId,CreatedAt);


    /* ============================================================
       24_SystemConfigurations.md
       ============================================================ */

    CREATE TABLE dbo.SystemConfigurations (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SystemConfigurations PRIMARY KEY,
        ConfigKey VARCHAR(100) NOT NULL,
        ConfigValue NVARCHAR(2000) NULL,
        ConfigGroup VARCHAR(50) NOT NULL,
        ConfigDescription NVARCHAR(500) NULL,
        IsEnabled BIT NOT NULL CONSTRAINT DF_SystemConfigurations_IsEnabled DEFAULT (1),
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_SystemConfigurations_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_SystemConfigurations_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedByUserId BIGINT NULL,
        RowVersion ROWVERSION NOT NULL,
        CONSTRAINT UQ_SystemConfigurations_Key UNIQUE (ConfigKey),
        CONSTRAINT FK_SystemConfigurations_Updater FOREIGN KEY (UpdatedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
    );
    CREATE INDEX IX_SystemConfigurations_Group_Enabled ON dbo.SystemConfigurations(ConfigGroup,IsEnabled);


    /* ============================================================
       25_AuditLogs.md
       ============================================================ */

    CREATE TABLE dbo.AuditLogs (
        Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
        TraceId VARCHAR(64) NOT NULL,
        ActorUserId BIGINT NULL,
        ActorType TINYINT NOT NULL,
        ModuleCode VARCHAR(50) NOT NULL,
        ActionCode VARCHAR(100) NOT NULL,
        ResourceType VARCHAR(50) NULL,
        ResourceId VARCHAR(64) NULL,
        ActionResult TINYINT NOT NULL,
        ClientIp VARCHAR(45) NULL,
        UserAgent NVARCHAR(512) NULL,
        ActionSummary NVARCHAR(1000) NULL,
        CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_AuditLogs_Actor FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
        CONSTRAINT CK_AuditLogs_ActorType CHECK (ActorType IN (1,2,3)),
        CONSTRAINT CK_AuditLogs_Result CHECK (ActionResult IN (1,2))
    );
    CREATE INDEX IX_AuditLogs_TraceId ON dbo.AuditLogs(TraceId);
    CREATE INDEX IX_AuditLogs_Actor_Time ON dbo.AuditLogs(ActorUserId,CreatedAt);
    CREATE INDEX IX_AuditLogs_Module_Action_Time ON dbo.AuditLogs(ModuleCode,ActionCode,CreatedAt);
    CREATE INDEX IX_AuditLogs_Resource_Time ON dbo.AuditLogs(ResourceType,ResourceId,CreatedAt);


    /* ============================================================
       延迟外键与跨表复合关系
       ============================================================ */

    -- Users 与 FileRecords 存在循环引用，头像外键延迟到 FileRecords 建立后添加。
    ALTER TABLE dbo.Users
        ADD CONSTRAINT FK_Users_AvatarFile
        FOREIGN KEY (AvatarFileId) REFERENCES dbo.FileRecords(Id) ON DELETE NO ACTION;

    -- 成交记录必须与所引用报价的货源、司机、车辆及货源版本完全一致。
    ALTER TABLE dbo.FreightDeals
        ADD CONSTRAINT FK_FreightDeals_QuotationMatch
        FOREIGN KEY (QuotationId, FreightId, DriverId, VehicleId, FreightVersion)
        REFERENCES dbo.Quotations(Id, FreightId, DriverId, VehicleId, FreightVersion)
        ON DELETE NO ACTION;

    -- 成交记录中的发布人及货源版本必须与对应货源一致。
    ALTER TABLE dbo.FreightDeals
        ADD CONSTRAINT FK_FreightDeals_FreightPublisherVersion
        FOREIGN KEY (FreightId, PublisherUserId, FreightVersion)
        REFERENCES dbo.Freights(Id, PublisherUserId, FreightVersion)
        ON DELETE NO ACTION;


    /* ============================================================
       全库常用查询索引（基线建议，后续按执行计划复核）
       ============================================================ */

    CREATE INDEX IX_UserSessions_User_Expiry ON dbo.UserSessions(UserId,ExpiresAt);

    CREATE INDEX IX_UserSessions_User_Revoked ON dbo.UserSessions(UserId,RevokedAt);

    CREATE INDEX IX_Drivers_Status_Audit ON dbo.Drivers(DriverStatus,AuditStatus);

    CREATE INDEX IX_DriverCertificates_Driver_Type_Status ON dbo.DriverCertificates(DriverId,CertificateType,CertificateStatus);

    CREATE INDEX IX_Vehicles_Owner_Status ON dbo.Vehicles(OwnerUserId,VehicleStatus);

    CREATE INDEX IX_DriverVehicles_Driver_Vehicle_Status_Range ON dbo.DriverVehicles(DriverId,VehicleId,AuthorizationStatus,StartAt,EndAt);

    CREATE INDEX IX_Freights_Status_Audit_Published ON dbo.Freights(FreightStatus,AuditStatus,PublishedAt);

    CREATE INDEX IX_Freights_Publisher_Created ON dbo.Freights(PublisherUserId,CreatedAt);

    CREATE INDEX IX_Freights_Route_Status ON dbo.Freights(OriginProvinceCode,OriginCityCode,DestinationProvinceCode,DestinationCityCode,FreightStatus,AuditStatus);

    CREATE INDEX IX_Quotations_Freight_Status ON dbo.Quotations(FreightId,QuotationStatus);

    CREATE INDEX IX_Quotations_Driver_Created ON dbo.Quotations(DriverId,CreatedAt);

    CREATE INDEX IX_Quotations_Vehicle ON dbo.Quotations(VehicleId);

    CREATE INDEX IX_QuotationRecords_Operator_Created ON dbo.QuotationRecords(OperatorUserId,CreatedAt);

    CREATE INDEX IX_FreightDeals_Publisher_Created ON dbo.FreightDeals(PublisherUserId,CreatedAt);

    CREATE INDEX IX_FreightDeals_Driver_Created ON dbo.FreightDeals(DriverId,CreatedAt);

    CREATE INDEX IX_FreightDeals_Vehicle_Created ON dbo.FreightDeals(VehicleId,CreatedAt);

    CREATE INDEX IX_FreightDeals_Status_Created ON dbo.FreightDeals(DealStatus,CreatedAt);

    CREATE INDEX IX_FreightDealRecords_Operator_Created ON dbo.FreightDealRecords(OperatorUserId,CreatedAt);

    CREATE INDEX IX_FileRecords_Uploader_Time ON dbo.FileRecords(UploadedByUserId,UploadedAt);

    CREATE INDEX IX_FileRecords_Category_Status ON dbo.FileRecords(FileCategory,FileStatus);


    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
