/*
城际物流平台 V1.0 — 建库后结构核验 SQL
在建库脚本成功执行后运行。结果用于人工核验，不替代集成测试。
*/
SET NOCOUNT ON;

DECLARE @ExpectedTables TABLE (TableName SYSNAME PRIMARY KEY);
INSERT INTO @ExpectedTables(TableName) VALUES
('Users'),('UserIdentities'),('UserSessions'),
('Roles'),('Permissions'),('UserRoles'),('RolePermissions'),
('Drivers'),('DriverCertificates'),('DriverAuditRecords'),
('Vehicles'),('VehicleCertificates'),('DriverVehicles'),('VehicleAuditRecords'),
('Freights'),('FreightTargets'),('FreightAttachments'),('FreightAuditRecords'),
('Quotations'),('QuotationRecords'),
('FreightDeals'),('FreightDealRecords'),
('FileRecords'),('SystemConfigurations'),('AuditLogs');

SELECT e.TableName,
       CASE WHEN t.object_id IS NULL THEN N'MISSING' ELSE N'OK' END AS CheckResult
FROM @ExpectedTables e
LEFT JOIN sys.tables t ON t.name=e.TableName AND SCHEMA_NAME(t.schema_id)=N'dbo'
ORDER BY e.TableName;

SELECT COUNT(*) AS ActualBusinessTableCount
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id=t.schema_id
WHERE s.name=N'dbo'
  AND t.name IN (SELECT TableName FROM @ExpectedTables);

-- 检查所有外键是否采用 NO ACTION（delete_referential_action=0）
SELECT fk.name, OBJECT_NAME(fk.parent_object_id) AS ParentTable,
       OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
       fk.delete_referential_action_desc
FROM sys.foreign_keys fk
WHERE fk.parent_object_id IN (
    SELECT t.object_id FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id
    WHERE s.name=N'dbo' AND t.name IN (SELECT TableName FROM @ExpectedTables)
)
AND fk.delete_referential_action <> 0;

-- 检查关键过滤唯一索引
SELECT OBJECT_NAME(i.object_id) AS TableName, i.name, i.is_unique, i.has_filter, i.filter_definition
FROM sys.indexes i
WHERE i.name IN (
    N'UX_UserSessions_ReplacedBy',
    N'UX_DriverCertificates_Current',
    N'UX_Vehicles_Plate_Active',
    N'UX_VehicleCertificates_Current',
    N'UX_Quotations_Active_Freight_Driver'
)
ORDER BY TableName, i.name;

-- 检查成交复合外键是否存在
SELECT fk.name, OBJECT_NAME(fk.parent_object_id) AS ParentTable,
       OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable
FROM sys.foreign_keys fk
WHERE fk.name IN (
    N'FK_FreightDeals_QuotationMatch',
    N'FK_FreightDeals_FreightPublisherVersion',
    N'FK_Users_AvatarFile'
);
