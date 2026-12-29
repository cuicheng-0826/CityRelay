using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityRelay.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Permissions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PermissionCode = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    PermissionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModuleCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permissions", x => x.Id);
                    table.UniqueConstraint("UQ_Permissions_Code", x => x.PermissionCode);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                    table.UniqueConstraint("UQ_Roles_RoleCode", x => x.RoleCode);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                columns: table => new
                {
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    PermissionId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_RolePermissions_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permissions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RolePermissions_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TraceId = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    ActorUserId = table.Column<long>(type: "bigint", nullable: true),
                    ActorType = table.Column<byte>(type: "tinyint", nullable: false),
                    ModuleCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    ActionCode = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    ResourceType = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    ResourceId = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    ActionResult = table.Column<byte>(type: "tinyint", nullable: false),
                    ClientIp = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ActionSummary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.CheckConstraint("CK_AuditLogs_ActorType", "[ActorType] IN (1, 2, 3)");
                    table.CheckConstraint("CK_AuditLogs_Result", "[ActionResult] IN (1, 2)");
                });

            migrationBuilder.CreateTable(
                name: "DriverAuditRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AuditRecordNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    DriverId = table.Column<long>(type: "bigint", nullable: false),
                    AuditAction = table.Column<byte>(type: "tinyint", nullable: false),
                    PreviousAuditStatus = table.Column<byte>(type: "tinyint", nullable: true),
                    CurrentAuditStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    AuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OperatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    OperatorType = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverAuditRecords", x => x.Id);
                    table.UniqueConstraint("UQ_DriverAuditRecords_No", x => x.AuditRecordNo);
                    table.CheckConstraint("CK_DriverAuditRecords_Action", "[AuditAction] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_DriverAuditRecords_Operator", "[OperatorType] IN (1, 2, 3)");
                    table.CheckConstraint("CK_DriverAuditRecords_Status", "([PreviousAuditStatus] IS NULL OR [PreviousAuditStatus] IN (1, 2, 3, 4)) AND [CurrentAuditStatus] IN (1, 2, 3, 4)");
                });

            migrationBuilder.CreateTable(
                name: "DriverCertificates",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CertificateNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    DriverId = table.Column<long>(type: "bigint", nullable: false),
                    CertificateType = table.Column<byte>(type: "tinyint", nullable: false),
                    CertificateNumberCiphertext = table.Column<byte[]>(type: "varbinary(512)", nullable: true),
                    CertificateNumberHash = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    FrontFileId = table.Column<long>(type: "bigint", nullable: true),
                    BackFileId = table.Column<long>(type: "bigint", nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CertificateStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    AuditedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    AuditedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    AuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverCertificates", x => x.Id);
                    table.UniqueConstraint("UQ_DriverCertificates_No", x => x.CertificateNo);
                    table.CheckConstraint("CK_DriverCertificates_Dates", "[IssueDate] IS NULL OR [ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
                    table.CheckConstraint("CK_DriverCertificates_NumberPair", "([CertificateNumberCiphertext] IS NULL AND [CertificateNumberHash] IS NULL) OR ([CertificateNumberCiphertext] IS NOT NULL AND [CertificateNumberHash] IS NOT NULL)");
                    table.CheckConstraint("CK_DriverCertificates_Status", "[CertificateStatus] IN (1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_DriverCertificates_Type", "[CertificateType] IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "Drivers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DriverNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    DriverName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DriverStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    AuditStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    LastAuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastAuditedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastAuditedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drivers", x => x.Id);
                    table.UniqueConstraint("UQ_Drivers_DriverNo", x => x.DriverNo);
                    table.UniqueConstraint("UQ_Drivers_UserId", x => x.UserId);
                    table.CheckConstraint("CK_Drivers_AuditStatus", "[AuditStatus] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Drivers_Status", "[DriverStatus] IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "DriverVehicles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DriverId = table.Column<long>(type: "bigint", nullable: false),
                    VehicleId = table.Column<long>(type: "bigint", nullable: false),
                    AuthorizationType = table.Column<byte>(type: "tinyint", nullable: false),
                    AuthorizationStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    StartAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    EndAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    AuthorizedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RevokedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverVehicles", x => x.Id);
                    table.CheckConstraint("CK_DriverVehicles_Range", "[EndAt] IS NULL OR [EndAt] > [StartAt]");
                    table.CheckConstraint("CK_DriverVehicles_Revoked", "([AuthorizationStatus] = 2 AND [RevokedAt] IS NOT NULL) OR [AuthorizationStatus] <> 2");
                    table.CheckConstraint("CK_DriverVehicles_Status", "[AuthorizationStatus] IN (1, 2, 3)");
                    table.CheckConstraint("CK_DriverVehicles_Type", "[AuthorizationType] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_DriverVehicles_Driver",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FileRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FileNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StorageProvider = table.Column<byte>(type: "tinyint", nullable: false),
                    StorageContainer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    FileExtension = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    ContentType = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    FileHash = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    FileCategory = table.Column<byte>(type: "tinyint", nullable: false),
                    FileStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    UploadedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    DeletedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileRecords", x => x.Id);
                    table.UniqueConstraint("UQ_FileRecords_No", x => x.FileNo);
                    table.UniqueConstraint("UQ_FileRecords_StorageLocation", x => new { x.StorageProvider, x.StorageContainer, x.StoragePath });
                    table.CheckConstraint("CK_FileRecords_Category", "[FileCategory] IN (1, 2, 3, 4, 5, 6, 7, 8, 9)");
                    table.CheckConstraint("CK_FileRecords_DeletedAt", "([FileStatus] = 2 AND [DeletedAt] IS NOT NULL) OR ([FileStatus] <> 2 AND [DeletedAt] IS NULL)");
                    table.CheckConstraint("CK_FileRecords_Provider", "[StorageProvider] IN (1, 2)");
                    table.CheckConstraint("CK_FileRecords_Size", "[FileSize] > 0");
                    table.CheckConstraint("CK_FileRecords_Status", "[FileStatus] IN (1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Nickname = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AvatarFileId = table.Column<long>(type: "bigint", nullable: true),
                    UserStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LastLoginAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.UniqueConstraint("UQ_Users_UserNo", x => x.UserNo);
                    table.CheckConstraint("CK_Users_UserStatus", "[UserStatus] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_Users_AvatarFile",
                        column: x => x.AvatarFileId,
                        principalTable: "FileRecords",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Freights",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FreightNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    PublisherUserId = table.Column<long>(type: "bigint", nullable: false),
                    FreightTitle = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CargoName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CargoDescription = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CargoType = table.Column<byte>(type: "tinyint", nullable: true),
                    Weight = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    WeightUnit = table.Column<byte>(type: "tinyint", nullable: true),
                    Volume = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    VolumeUnit = table.Column<byte>(type: "tinyint", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    QuantityUnit = table.Column<byte>(type: "tinyint", nullable: true),
                    OriginProvinceCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    OriginCityCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    OriginDistrictCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    OriginAddressCiphertext = table.Column<byte[]>(type: "varbinary(1024)", nullable: true),
                    DestinationProvinceCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    DestinationCityCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    DestinationDistrictCode = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    DestinationAddressCiphertext = table.Column<byte[]>(type: "varbinary(1024)", nullable: true),
                    LoadingContactName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LoadingContactPhoneCiphertext = table.Column<byte[]>(type: "varbinary(512)", nullable: true),
                    UnloadingContactName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UnloadingContactPhoneCiphertext = table.Column<byte[]>(type: "varbinary(512)", nullable: true),
                    LoadingTimeType = table.Column<byte>(type: "tinyint", nullable: false),
                    LoadingStartAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    LoadingEndAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RequiredVehicleType = table.Column<byte>(type: "tinyint", nullable: true),
                    RequiredVehicleLength = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    RequiredLoadWeight = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    PricingType = table.Column<byte>(type: "tinyint", nullable: false),
                    ExpectedPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CurrencyCode = table.Column<string>(type: "char(3)", nullable: false, defaultValue: "CNY"),
                    VisibilityType = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    FreightStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    AuditStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    FreightVersion = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    LastAuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastAuditedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastAuditedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Freights", x => x.Id);
                    table.UniqueConstraint("UQ_Freights_DealMatch", x => new { x.Id, x.PublisherUserId, x.FreightVersion });
                    table.UniqueConstraint("UQ_Freights_No", x => x.FreightNo);
                    table.CheckConstraint("CK_Freights_AuditStatus", "[AuditStatus] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Freights_LoadTime", "([LoadingTimeType] = 1 AND [LoadingStartAt] IS NOT NULL AND [LoadingEndAt] IS NOT NULL AND [LoadingEndAt] >= [LoadingStartAt]) OR ([LoadingTimeType] IN (2, 3) AND [LoadingStartAt] IS NULL AND [LoadingEndAt] IS NULL)");
                    table.CheckConstraint("CK_Freights_LoadTimeType", "[LoadingTimeType] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Freights_Pricing", "([PricingType] IN (1, 3) AND [ExpectedPrice] > 0) OR ([PricingType] = 2 AND [ExpectedPrice] IS NULL)");
                    table.CheckConstraint("CK_Freights_QuantityPair", "([Quantity] IS NULL AND [QuantityUnit] IS NULL) OR ([Quantity] > 0 AND [QuantityUnit] IS NOT NULL)");
                    table.CheckConstraint("CK_Freights_Status", "[FreightStatus] IN (1, 2, 3, 4, 5, 6, 7)");
                    table.CheckConstraint("CK_Freights_VehicleRequirements", "([RequiredVehicleType] IS NULL OR [RequiredVehicleType] IN (1, 2, 3, 4, 5, 6, 7, 8)) AND ([RequiredVehicleLength] IS NULL OR [RequiredVehicleLength] > 0) AND ([RequiredLoadWeight] IS NULL OR [RequiredLoadWeight] > 0)");
                    table.CheckConstraint("CK_Freights_Version", "[FreightVersion] >= 1");
                    table.CheckConstraint("CK_Freights_Visibility", "[VisibilityType] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Freights_VolumePair", "([Volume] IS NULL AND [VolumeUnit] IS NULL) OR ([Volume] > 0 AND [VolumeUnit] IS NOT NULL)");
                    table.CheckConstraint("CK_Freights_WeightPair", "([Weight] IS NULL AND [WeightUnit] IS NULL) OR ([Weight] > 0 AND [WeightUnit] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Freights_Auditor",
                        column: x => x.LastAuditedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Freights_Publisher",
                        column: x => x.PublisherUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SystemConfigurations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConfigKey = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    ConfigValue = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ConfigGroup = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    ConfigDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemConfigurations", x => x.Id);
                    table.UniqueConstraint("UQ_SystemConfigurations_Key", x => x.ConfigKey);
                    table.ForeignKey(
                        name: "FK_SystemConfigurations_Updater",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserIdentities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ProviderCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    ProviderAppScope = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    IdentityValueCiphertext = table.Column<byte[]>(type: "varbinary(512)", nullable: true),
                    IdentityValueHash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserIdentities", x => x.Id);
                    table.UniqueConstraint("UQ_UserIdentities_ProviderScopeHash", x => new { x.ProviderCode, x.ProviderAppScope, x.IdentityValueHash });
                    table.CheckConstraint("CK_UserIdentities_Verified", "([IsVerified] = 0 AND [VerifiedAt] IS NULL) OR ([IsVerified] = 1 AND [VerifiedAt] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_UserIdentities_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    AssignedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_AssignedBy",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserSessions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    RefreshTokenHash = table.Column<byte[]>(type: "binary(32)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LastUsedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ReplacedBySessionId = table.Column<long>(type: "bigint", nullable: true),
                    ClientIp = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSessions", x => x.Id);
                    table.UniqueConstraint("UQ_UserSessions_SessionNo", x => x.SessionNo);
                    table.UniqueConstraint("UQ_UserSessions_TokenHash", x => x.RefreshTokenHash);
                    table.CheckConstraint("CK_UserSessions_Expiry", "[ExpiresAt] > [CreatedAt]");
                    table.CheckConstraint("CK_UserSessions_NotSelf", "[ReplacedBySessionId] IS NULL OR [ReplacedBySessionId] <> [Id]");
                    table.ForeignKey(
                        name: "FK_UserSessions_UserSessions_ReplacedBySessionId",
                        column: x => x.ReplacedBySessionId,
                        principalTable: "UserSessions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Vehicles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VehicleNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    OwnerUserId = table.Column<long>(type: "bigint", nullable: false),
                    PlateNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PlateNumberNormalized = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VehicleType = table.Column<byte>(type: "tinyint", nullable: false),
                    VehicleLength = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    LoadWeight = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    VehicleStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    AuditStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    LastAuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastAuditedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    LastAuditedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehicles", x => x.Id);
                    table.UniqueConstraint("UQ_Vehicles_VehicleNo", x => x.VehicleNo);
                    table.CheckConstraint("CK_Vehicles_AuditStatus", "[AuditStatus] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_Vehicles_Dimensions", "([VehicleLength] IS NULL OR [VehicleLength] > 0) AND ([LoadWeight] IS NULL OR [LoadWeight] > 0)");
                    table.CheckConstraint("CK_Vehicles_Status", "[VehicleStatus] IN (1, 2, 3)");
                    table.CheckConstraint("CK_Vehicles_Type", "[VehicleType] IN (1, 2, 3, 4, 5, 6, 7, 8)");
                    table.ForeignKey(
                        name: "FK_Vehicles_Auditor",
                        column: x => x.LastAuditedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Vehicles_Owner",
                        column: x => x.OwnerUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FreightAttachments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FreightId = table.Column<long>(type: "bigint", nullable: false),
                    FileId = table.Column<long>(type: "bigint", nullable: false),
                    AttachmentType = table.Column<byte>(type: "tinyint", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreightAttachments", x => x.Id);
                    table.UniqueConstraint("UQ_FreightAttachments_Freight_File", x => new { x.FreightId, x.FileId });
                    table.CheckConstraint("CK_FreightAttachments_Sort", "[SortOrder] >= 0");
                    table.CheckConstraint("CK_FreightAttachments_Type", "[AttachmentType] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_FreightAttachments_File",
                        column: x => x.FileId,
                        principalTable: "FileRecords",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightAttachments_Freight",
                        column: x => x.FreightId,
                        principalTable: "Freights",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FreightAuditRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AuditRecordNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    FreightId = table.Column<long>(type: "bigint", nullable: false),
                    FreightVersion = table.Column<int>(type: "int", nullable: false),
                    AuditAction = table.Column<byte>(type: "tinyint", nullable: false),
                    PreviousAuditStatus = table.Column<byte>(type: "tinyint", nullable: true),
                    CurrentAuditStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    AuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OperatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    OperatorType = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreightAuditRecords", x => x.Id);
                    table.UniqueConstraint("UQ_FreightAuditRecords_No", x => x.AuditRecordNo);
                    table.CheckConstraint("CK_FreightAuditRecords_Action", "[AuditAction] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_FreightAuditRecords_Operator", "[OperatorType] IN (1, 2, 3)");
                    table.CheckConstraint("CK_FreightAuditRecords_Status", "([PreviousAuditStatus] IS NULL OR [PreviousAuditStatus] IN (1, 2, 3, 4)) AND [CurrentAuditStatus] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_FreightAuditRecords_Version", "[FreightVersion] >= 1");
                    table.ForeignKey(
                        name: "FK_FreightAuditRecords_Freight",
                        column: x => x.FreightId,
                        principalTable: "Freights",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightAuditRecords_Operator",
                        column: x => x.OperatorUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FreightTargets",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FreightId = table.Column<long>(type: "bigint", nullable: false),
                    TargetDriverId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedByUserId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreightTargets", x => x.Id);
                    table.UniqueConstraint("UQ_FreightTargets_Freight_Driver", x => new { x.FreightId, x.TargetDriverId });
                    table.ForeignKey(
                        name: "FK_FreightTargets_Creator",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightTargets_Driver",
                        column: x => x.TargetDriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightTargets_Freight",
                        column: x => x.FreightId,
                        principalTable: "Freights",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Quotations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    QuotationNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    FreightId = table.Column<long>(type: "bigint", nullable: false),
                    DriverId = table.Column<long>(type: "bigint", nullable: false),
                    VehicleId = table.Column<long>(type: "bigint", nullable: false),
                    FreightVersion = table.Column<int>(type: "int", nullable: false),
                    QuotationAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", nullable: false, defaultValue: "CNY"),
                    QuotationRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    QuotationStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    NegotiationRound = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LastNegotiatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    AcceptedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RejectedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    InvalidatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    VehiclePlateNumberSnapshot = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VehicleTypeSnapshot = table.Column<byte>(type: "tinyint", nullable: false),
                    VehicleLengthSnapshot = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    VehicleLoadWeightSnapshot = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quotations", x => x.Id);
                    table.UniqueConstraint("UQ_Quotations_DealMatch", x => new { x.Id, x.FreightId, x.DriverId, x.VehicleId, x.FreightVersion });
                    table.UniqueConstraint("UQ_Quotations_No", x => x.QuotationNo);
                    table.CheckConstraint("CK_Quotations_Active", "([QuotationStatus] IN (1, 2) AND [IsActive] = 1) OR ([QuotationStatus] IN (3, 4, 5, 6, 7) AND [IsActive] = 0)");
                    table.CheckConstraint("CK_Quotations_Amount", "[QuotationAmount] > 0");
                    table.CheckConstraint("CK_Quotations_Round", "[NegotiationRound] >= 0");
                    table.CheckConstraint("CK_Quotations_Status", "[QuotationStatus] IN (1, 2, 3, 4, 5, 6, 7)");
                    table.CheckConstraint("CK_Quotations_VehicleSnapshot", "[VehicleTypeSnapshot] IN (1, 2, 3, 4, 5, 6, 7, 8) AND ([VehicleLengthSnapshot] IS NULL OR [VehicleLengthSnapshot] > 0) AND ([VehicleLoadWeightSnapshot] IS NULL OR [VehicleLoadWeightSnapshot] > 0)");
                    table.CheckConstraint("CK_Quotations_Version", "[FreightVersion] >= 1");
                    table.ForeignKey(
                        name: "FK_Quotations_Driver",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Quotations_Freight",
                        column: x => x.FreightId,
                        principalTable: "Freights",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Quotations_Vehicle",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "VehicleAuditRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AuditRecordNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    VehicleId = table.Column<long>(type: "bigint", nullable: false),
                    AuditAction = table.Column<byte>(type: "tinyint", nullable: false),
                    PreviousAuditStatus = table.Column<byte>(type: "tinyint", nullable: true),
                    CurrentAuditStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    AuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OperatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    OperatorType = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleAuditRecords", x => x.Id);
                    table.UniqueConstraint("UQ_VehicleAuditRecords_No", x => x.AuditRecordNo);
                    table.CheckConstraint("CK_VehicleAuditRecords_Action", "[AuditAction] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_VehicleAuditRecords_Operator", "[OperatorType] IN (1, 2, 3)");
                    table.CheckConstraint("CK_VehicleAuditRecords_Status", "([PreviousAuditStatus] IS NULL OR [PreviousAuditStatus] IN (1, 2, 3, 4)) AND [CurrentAuditStatus] IN (1, 2, 3, 4)");
                    table.ForeignKey(
                        name: "FK_VehicleAuditRecords_Operator",
                        column: x => x.OperatorUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VehicleAuditRecords_Vehicle",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "VehicleCertificates",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CertificateNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    VehicleId = table.Column<long>(type: "bigint", nullable: false),
                    CertificateType = table.Column<byte>(type: "tinyint", nullable: false),
                    CertificateNumberCiphertext = table.Column<byte[]>(type: "varbinary(512)", nullable: true),
                    CertificateNumberHash = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    FileId = table.Column<long>(type: "bigint", nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CertificateStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    AuditedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    AuditedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    AuditRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleCertificates", x => x.Id);
                    table.UniqueConstraint("UQ_VehicleCertificates_No", x => x.CertificateNo);
                    table.CheckConstraint("CK_VehicleCertificates_Dates", "[IssueDate] IS NULL OR [ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
                    table.CheckConstraint("CK_VehicleCertificates_NumberPair", "([CertificateNumberCiphertext] IS NULL AND [CertificateNumberHash] IS NULL) OR ([CertificateNumberCiphertext] IS NOT NULL AND [CertificateNumberHash] IS NOT NULL)");
                    table.CheckConstraint("CK_VehicleCertificates_Status", "[CertificateStatus] IN (1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_VehicleCertificates_Type", "[CertificateType] IN (1, 2, 3, 4)");
                    table.ForeignKey(
                        name: "FK_VehicleCertificates_Auditor",
                        column: x => x.AuditedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VehicleCertificates_File",
                        column: x => x.FileId,
                        principalTable: "FileRecords",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VehicleCertificates_Vehicle",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FreightDeals",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DealNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    FreightId = table.Column<long>(type: "bigint", nullable: false),
                    QuotationId = table.Column<long>(type: "bigint", nullable: false),
                    PublisherUserId = table.Column<long>(type: "bigint", nullable: false),
                    DriverId = table.Column<long>(type: "bigint", nullable: false),
                    VehicleId = table.Column<long>(type: "bigint", nullable: false),
                    FreightVersion = table.Column<int>(type: "int", nullable: false),
                    DealAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CurrencyCode = table.Column<string>(type: "char(3)", nullable: false, defaultValue: "CNY"),
                    DealStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    DealRemark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AcceptedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                    CloseRequestedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    CloseRequestedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    CloseRequestReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    ClosedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    CloseReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FreightTitleSnapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CargoNameSnapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CargoDescriptionSnapshot = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    WeightSnapshot = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    WeightUnitSnapshot = table.Column<byte>(type: "tinyint", nullable: true),
                    VolumeSnapshot = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    VolumeUnitSnapshot = table.Column<byte>(type: "tinyint", nullable: true),
                    QuantitySnapshot = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    QuantityUnitSnapshot = table.Column<byte>(type: "tinyint", nullable: true),
                    OriginProvinceCodeSnapshot = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    OriginCityCodeSnapshot = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    OriginDistrictCodeSnapshot = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    OriginAddressCiphertextSnapshot = table.Column<byte[]>(type: "varbinary(1024)", nullable: true),
                    DestinationProvinceCodeSnapshot = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    DestinationCityCodeSnapshot = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    DestinationDistrictCodeSnapshot = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: true),
                    DestinationAddressCiphertextSnapshot = table.Column<byte[]>(type: "varbinary(1024)", nullable: true),
                    LoadingTimeTypeSnapshot = table.Column<byte>(type: "tinyint", nullable: false),
                    LoadingStartAtSnapshot = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    LoadingEndAtSnapshot = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    RequiredVehicleTypeSnapshot = table.Column<byte>(type: "tinyint", nullable: true),
                    VehiclePlateNumberSnapshot = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VehicleTypeSnapshot = table.Column<byte>(type: "tinyint", nullable: false),
                    VehicleLengthSnapshot = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    VehicleLoadWeightSnapshot = table.Column<decimal>(type: "decimal(10,3)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreightDeals", x => x.Id);
                    table.UniqueConstraint("UQ_FreightDeals_Freight", x => x.FreightId);
                    table.UniqueConstraint("UQ_FreightDeals_No", x => x.DealNo);
                    table.UniqueConstraint("UQ_FreightDeals_Quotation", x => x.QuotationId);
                    table.CheckConstraint("CK_FreightDeals_Amount", "[DealAmount] > 0");
                    table.CheckConstraint("CK_FreightDeals_CloseFields", "([DealStatus] = 1 AND [CloseRequestedByUserId] IS NULL AND [CloseRequestedAt] IS NULL AND [CloseRequestReason] IS NULL AND [ClosedAt] IS NULL AND [ClosedByUserId] IS NULL AND [CloseReason] IS NULL) OR ([DealStatus] = 2 AND [CloseRequestedByUserId] IS NOT NULL AND [CloseRequestedAt] IS NOT NULL AND [CloseRequestReason] IS NOT NULL AND [ClosedAt] IS NULL AND [ClosedByUserId] IS NULL AND [CloseReason] IS NULL) OR ([DealStatus] IN (3, 4) AND [CloseRequestedByUserId] IS NULL AND [CloseRequestedAt] IS NULL AND [CloseRequestReason] IS NULL AND [ClosedAt] IS NOT NULL AND [ClosedByUserId] IS NOT NULL AND [CloseReason] IS NOT NULL)");
                    table.CheckConstraint("CK_FreightDeals_SnapshotType", "[VehicleTypeSnapshot] IN (1, 2, 3, 4, 5, 6, 7, 8)");
                    table.CheckConstraint("CK_FreightDeals_Status", "[DealStatus] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_FreightDeals_Version", "[FreightVersion] >= 1");
                    table.ForeignKey(
                        name: "FK_FreightDeals_CloseRequester",
                        column: x => x.CloseRequestedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDeals_ClosedBy",
                        column: x => x.ClosedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDeals_Driver",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDeals_Freight",
                        column: x => x.FreightId,
                        principalTable: "Freights",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDeals_FreightPublisherVersion",
                        columns: x => new { x.FreightId, x.PublisherUserId, x.FreightVersion },
                        principalTable: "Freights",
                        principalColumns: new[] { "Id", "PublisherUserId", "FreightVersion" });
                    table.ForeignKey(
                        name: "FK_FreightDeals_Publisher",
                        column: x => x.PublisherUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDeals_Quotation",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDeals_QuotationMatch",
                        columns: x => new { x.QuotationId, x.FreightId, x.DriverId, x.VehicleId, x.FreightVersion },
                        principalTable: "Quotations",
                        principalColumns: new[] { "Id", "FreightId", "DriverId", "VehicleId", "FreightVersion" });
                    table.ForeignKey(
                        name: "FK_FreightDeals_Vehicle",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "QuotationRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    QuotationId = table.Column<long>(type: "bigint", nullable: false),
                    SequenceNumber = table.Column<int>(type: "int", nullable: false),
                    FreightVersion = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<byte>(type: "tinyint", nullable: false),
                    PreviousAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    CurrentAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    PreviousStatus = table.Column<byte>(type: "tinyint", nullable: true),
                    CurrentStatus = table.Column<byte>(type: "tinyint", nullable: true),
                    OperatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    OperatorType = table.Column<byte>(type: "tinyint", nullable: false),
                    Remark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuotationRecords", x => x.Id);
                    table.UniqueConstraint("UQ_QuotationRecords_No", x => x.RecordNo);
                    table.UniqueConstraint("UQ_QuotationRecords_Sequence", x => new { x.QuotationId, x.SequenceNumber });
                    table.CheckConstraint("CK_QuotationRecords_Action", "[ActionType] IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10)");
                    table.CheckConstraint("CK_QuotationRecords_Amounts", "([PreviousAmount] IS NULL OR [PreviousAmount] > 0) AND ([CurrentAmount] IS NULL OR [CurrentAmount] > 0)");
                    table.CheckConstraint("CK_QuotationRecords_Operator", "[OperatorType] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_QuotationRecords_Sequence", "[SequenceNumber] >= 1");
                    table.CheckConstraint("CK_QuotationRecords_Version", "[FreightVersion] >= 1");
                    table.ForeignKey(
                        name: "FK_QuotationRecords_Operator",
                        column: x => x.OperatorUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_QuotationRecords_Quotation",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FreightDealRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordNo = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    DealId = table.Column<long>(type: "bigint", nullable: false),
                    SequenceNumber = table.Column<int>(type: "int", nullable: false),
                    ActionType = table.Column<byte>(type: "tinyint", nullable: false),
                    PreviousDealStatus = table.Column<byte>(type: "tinyint", nullable: true),
                    CurrentDealStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    OperatorUserId = table.Column<long>(type: "bigint", nullable: true),
                    OperatorType = table.Column<byte>(type: "tinyint", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Remark = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FreightDealRecords", x => x.Id);
                    table.UniqueConstraint("UQ_FreightDealRecords_No", x => x.RecordNo);
                    table.UniqueConstraint("UQ_FreightDealRecords_Sequence", x => new { x.DealId, x.SequenceNumber });
                    table.CheckConstraint("CK_FreightDealRecords_Action", "[ActionType] IN (1, 2, 3, 4, 5)");
                    table.CheckConstraint("CK_FreightDealRecords_Operator", "[OperatorType] IN (1, 2, 3, 4)");
                    table.CheckConstraint("CK_FreightDealRecords_Sequence", "[SequenceNumber] >= 1");
                    table.CheckConstraint("CK_FreightDealRecords_Status", "([PreviousDealStatus] IS NULL OR [PreviousDealStatus] IN (1, 2, 3, 4)) AND [CurrentDealStatus] IN (1, 2, 3, 4)");
                    table.ForeignKey(
                        name: "FK_FreightDealRecords_Deal",
                        column: x => x.DealId,
                        principalTable: "FreightDeals",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FreightDealRecords_Operator",
                        column: x => x.OperatorUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Actor_Time",
                table: "AuditLogs",
                columns: new[] { "ActorUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Module_Action_Time",
                table: "AuditLogs",
                columns: new[] { "ModuleCode", "ActionCode", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Resource_Time",
                table: "AuditLogs",
                columns: new[] { "ResourceType", "ResourceId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_TraceId",
                table: "AuditLogs",
                column: "TraceId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAuditRecords_DriverId",
                table: "DriverAuditRecords",
                column: "DriverId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAuditRecords_OperatorUserId",
                table: "DriverAuditRecords",
                column: "OperatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverCertificates_AuditedByUserId",
                table: "DriverCertificates",
                column: "AuditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverCertificates_BackFileId",
                table: "DriverCertificates",
                column: "BackFileId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverCertificates_Driver_Type_Status",
                table: "DriverCertificates",
                columns: new[] { "DriverId", "CertificateType", "CertificateStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverCertificates_FrontFileId",
                table: "DriverCertificates",
                column: "FrontFileId");

            migrationBuilder.CreateIndex(
                name: "UX_DriverCertificates_Current",
                table: "DriverCertificates",
                columns: new[] { "DriverId", "CertificateType" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Drivers_LastAuditedByUserId",
                table: "Drivers",
                column: "LastAuditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Drivers_Status_Audit",
                table: "Drivers",
                columns: new[] { "DriverStatus", "AuditStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverVehicles_AuthorizedByUserId",
                table: "DriverVehicles",
                column: "AuthorizedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverVehicles_Driver_Vehicle_Status_Range",
                table: "DriverVehicles",
                columns: new[] { "DriverId", "VehicleId", "AuthorizationStatus", "StartAt", "EndAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DriverVehicles_RevokedByUserId",
                table: "DriverVehicles",
                column: "RevokedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverVehicles_VehicleId",
                table: "DriverVehicles",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_FileRecords_Category_Status",
                table: "FileRecords",
                columns: new[] { "FileCategory", "FileStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_FileRecords_Uploader_Time",
                table: "FileRecords",
                columns: new[] { "UploadedByUserId", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightAttachments_FileId",
                table: "FreightAttachments",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_FreightAttachments_Freight_Type_Sort",
                table: "FreightAttachments",
                columns: new[] { "FreightId", "AttachmentType", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightAuditRecords_Freight_Version_Time",
                table: "FreightAuditRecords",
                columns: new[] { "FreightId", "FreightVersion", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightAuditRecords_OperatorUserId",
                table: "FreightAuditRecords",
                column: "OperatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FreightDealRecords_Deal_Time",
                table: "FreightDealRecords",
                columns: new[] { "DealId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDealRecords_Operator_Created",
                table: "FreightDealRecords",
                columns: new[] { "OperatorUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_ClosedByUserId",
                table: "FreightDeals",
                column: "ClosedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_CloseRequestedByUserId",
                table: "FreightDeals",
                column: "CloseRequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_Driver_Created",
                table: "FreightDeals",
                columns: new[] { "DriverId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_FreightId_PublisherUserId_FreightVersion",
                table: "FreightDeals",
                columns: new[] { "FreightId", "PublisherUserId", "FreightVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_Publisher_Created",
                table: "FreightDeals",
                columns: new[] { "PublisherUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_QuotationId_FreightId_DriverId_VehicleId_FreightVersion",
                table: "FreightDeals",
                columns: new[] { "QuotationId", "FreightId", "DriverId", "VehicleId", "FreightVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_Status_Created",
                table: "FreightDeals",
                columns: new[] { "DealStatus", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightDeals_Vehicle_Created",
                table: "FreightDeals",
                columns: new[] { "VehicleId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Freights_LastAuditedByUserId",
                table: "Freights",
                column: "LastAuditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Freights_Publisher_Created",
                table: "Freights",
                columns: new[] { "PublisherUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Freights_Route_Status",
                table: "Freights",
                columns: new[] { "OriginProvinceCode", "OriginCityCode", "DestinationProvinceCode", "DestinationCityCode", "FreightStatus", "AuditStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Freights_Status_Audit_Published",
                table: "Freights",
                columns: new[] { "FreightStatus", "AuditStatus", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FreightTargets_CreatedByUserId",
                table: "FreightTargets",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_FreightTargets_Driver_Freight",
                table: "FreightTargets",
                columns: new[] { "TargetDriverId", "FreightId" });

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_Module_Enabled",
                table: "Permissions",
                columns: new[] { "ModuleCode", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_QuotationRecords_Operator_Created",
                table: "QuotationRecords",
                columns: new[] { "OperatorUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_QuotationRecords_Quotation_Time",
                table: "QuotationRecords",
                columns: new[] { "QuotationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_Driver_Created",
                table: "Quotations",
                columns: new[] { "DriverId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_Freight_Status",
                table: "Quotations",
                columns: new[] { "FreightId", "QuotationStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_Vehicle",
                table: "Quotations",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "UX_Quotations_Active_Freight_Driver",
                table: "Quotations",
                columns: new[] { "FreightId", "DriverId" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_PermissionId_RoleId",
                table: "RolePermissions",
                columns: new[] { "PermissionId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_SystemConfigurations_Group_Enabled",
                table: "SystemConfigurations",
                columns: new[] { "ConfigGroup", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_SystemConfigurations_UpdatedByUserId",
                table: "SystemConfigurations",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserIdentities_UserId_ProviderCode",
                table: "UserIdentities",
                columns: new[] { "UserId", "ProviderCode" });

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_AssignedByUserId",
                table: "UserRoles",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId_UserId",
                table: "UserRoles",
                columns: new[] { "RoleId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_AvatarFileId",
                table: "Users",
                column: "AvatarFileId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSessions_User_Expiry",
                table: "UserSessions",
                columns: new[] { "UserId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_UserSessions_User_Revoked",
                table: "UserSessions",
                columns: new[] { "UserId", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_UserSessions_ReplacedBy",
                table: "UserSessions",
                column: "ReplacedBySessionId",
                unique: true,
                filter: "[ReplacedBySessionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleAuditRecords_OperatorUserId",
                table: "VehicleAuditRecords",
                column: "OperatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleAuditRecords_VehicleId",
                table: "VehicleAuditRecords",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCertificates_AuditedByUserId",
                table: "VehicleCertificates",
                column: "AuditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCertificates_FileId",
                table: "VehicleCertificates",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "UX_VehicleCertificates_Current",
                table: "VehicleCertificates",
                columns: new[] { "VehicleId", "CertificateType" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_LastAuditedByUserId",
                table: "Vehicles",
                column: "LastAuditedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_Owner_Status",
                table: "Vehicles",
                columns: new[] { "OwnerUserId", "VehicleStatus" });

            migrationBuilder.CreateIndex(
                name: "UX_Vehicles_Plate_Active",
                table: "Vehicles",
                column: "PlateNumberNormalized",
                unique: true,
                filter: "[VehicleStatus] <> 3");

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_Actor",
                table: "AuditLogs",
                column: "ActorUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverAuditRecords_Drivers_DriverId",
                table: "DriverAuditRecords",
                column: "DriverId",
                principalTable: "Drivers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverAuditRecords_Operator",
                table: "DriverAuditRecords",
                column: "OperatorUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverCertificates_Auditor",
                table: "DriverCertificates",
                column: "AuditedByUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverCertificates_BackFile",
                table: "DriverCertificates",
                column: "BackFileId",
                principalTable: "FileRecords",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverCertificates_FrontFile",
                table: "DriverCertificates",
                column: "FrontFileId",
                principalTable: "FileRecords",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverCertificates_Drivers_DriverId",
                table: "DriverCertificates",
                column: "DriverId",
                principalTable: "Drivers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Drivers_Auditor",
                table: "Drivers",
                column: "LastAuditedByUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Drivers_Users_UserId",
                table: "Drivers",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverVehicles_AuthorizedBy",
                table: "DriverVehicles",
                column: "AuthorizedByUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverVehicles_RevokedBy",
                table: "DriverVehicles",
                column: "RevokedByUserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_DriverVehicles_Vehicle",
                table: "DriverVehicles",
                column: "VehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_FileRecords_Uploader",
                table: "FileRecords",
                column: "UploadedByUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FileRecords_Uploader",
                table: "FileRecords");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "DriverAuditRecords");

            migrationBuilder.DropTable(
                name: "DriverCertificates");

            migrationBuilder.DropTable(
                name: "DriverVehicles");

            migrationBuilder.DropTable(
                name: "FreightAttachments");

            migrationBuilder.DropTable(
                name: "FreightAuditRecords");

            migrationBuilder.DropTable(
                name: "FreightDealRecords");

            migrationBuilder.DropTable(
                name: "FreightTargets");

            migrationBuilder.DropTable(
                name: "QuotationRecords");

            migrationBuilder.DropTable(
                name: "RolePermissions");

            migrationBuilder.DropTable(
                name: "SystemConfigurations");

            migrationBuilder.DropTable(
                name: "UserIdentities");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "UserSessions");

            migrationBuilder.DropTable(
                name: "VehicleAuditRecords");

            migrationBuilder.DropTable(
                name: "VehicleCertificates");

            migrationBuilder.DropTable(
                name: "FreightDeals");

            migrationBuilder.DropTable(
                name: "Permissions");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Quotations");

            migrationBuilder.DropTable(
                name: "Drivers");

            migrationBuilder.DropTable(
                name: "Freights");

            migrationBuilder.DropTable(
                name: "Vehicles");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "FileRecords");
        }
    }
}
