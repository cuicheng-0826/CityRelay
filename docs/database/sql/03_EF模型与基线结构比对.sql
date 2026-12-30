/*
城际物流平台 V1.0 — EF Core 模型库与 R3.1 基线库结构比对
用途：把 EF Core 模型（EnsureCreated 或 Migration 生成）建出的库与 R3.1 基线库逐项比对，输出差异清单。

用法（sqlcmd 变量传入两个库名，两个库须在同一实例）：
sqlcmd -S <server> -U <user> -P <pwd> -C -N -b -W -s "|" ^
  -v BaseDb=CityRelay_R31_Verify ModelDb=CityRelay_EfModel ^
  -i "docs/database/sql/03_EF模型与基线结构比对.sql"

说明：
1. 各结果集按差异类别输出；结果集为空表示该类别无差异。
2. CHECK 表达式与索引过滤条件做了归一化（去方括号、去空格、转大写）后再比较，避免等价写法被误判为差异。
3. 默认值约束（DF_*）单独输出：EF Core 不生成命名默认约束，属预期差异，仅供人工核对，不计入结构差异统计。
*/
SET NOCOUNT ON;

DECLARE @sql NVARCHAR(MAX);

IF OBJECT_ID('tempdb..#Tbl') IS NOT NULL DROP TABLE #Tbl;
CREATE TABLE #Tbl (Side CHAR(1), TableName SYSNAME);

IF OBJECT_ID('tempdb..#Col') IS NOT NULL DROP TABLE #Col;
CREATE TABLE #Col (Side CHAR(1), TableName SYSNAME, ColumnName SYSNAME, TypeName NVARCHAR(100),
                   IsNullable BIT, IsIdentity BIT, ColOrder INT);

IF OBJECT_ID('tempdb..#Fk') IS NOT NULL DROP TABLE #Fk;
CREATE TABLE #Fk (Side CHAR(1), ParentTable SYSNAME, FkName SYSNAME, ParentCols NVARCHAR(400),
                  RefTable SYSNAME, DeleteAction NVARCHAR(60));

IF OBJECT_ID('tempdb..#Idx') IS NOT NULL DROP TABLE #Idx;
CREATE TABLE #Idx (Side CHAR(1), TableName SYSNAME, IndexName SYSNAME, IsUnique BIT, IsPrimaryKey BIT,
                   IsUniqueConstraint BIT, HasFilter BIT, FilterDefinition NVARCHAR(400),
                   KeyCols NVARCHAR(400), IncludeCols NVARCHAR(400));

IF OBJECT_ID('tempdb..#Ck') IS NOT NULL DROP TABLE #Ck;
CREATE TABLE #Ck (Side CHAR(1), TableName SYSNAME, CkName SYSNAME, Definition NVARCHAR(1000));

IF OBJECT_ID('tempdb..#Df') IS NOT NULL DROP TABLE #Df;
CREATE TABLE #Df (Side CHAR(1), TableName SYSNAME, DfName SYSNAME, ColumnName SYSNAME, Definition NVARCHAR(400));

DECLARE @side CHAR(1), @db SYSNAME;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT 'B', '$(BaseDb)' UNION ALL SELECT 'M', '$(ModelDb)';
OPEN c;
FETCH NEXT FROM c INTO @side, @db;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'
    INSERT INTO #Tbl (Side, TableName)
    SELECT @side, t.name
    FROM [' + @db + N'].sys.tables t
    JOIN [' + @db + N'].sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = N''dbo'';';
    EXEC sp_executesql @sql, N'@side CHAR(1)', @side = @side;

    SET @sql = N'
    INSERT INTO #Col (Side, TableName, ColumnName, TypeName, IsNullable, IsIdentity, ColOrder)
    SELECT @side, t.name, c.name,
           UPPER(TYPE_NAME(c.user_type_id))
             + CASE WHEN TYPE_NAME(c.user_type_id) IN (N''varchar'',N''nvarchar'',N''varbinary'',N''binary'',N''char'',N''nchar'')
                    THEN N''('' + CONVERT(NVARCHAR(10), c.max_length) + N'')''
                    WHEN TYPE_NAME(c.user_type_id) IN (N''decimal'',N''numeric'')
                    THEN N''('' + CONVERT(NVARCHAR(10), c.precision) + N'','' + CONVERT(NVARCHAR(10), c.scale) + N'')''
                    ELSE N'''' END,
           c.is_nullable, c.is_identity, c.column_id
    FROM [' + @db + N'].sys.columns c
    JOIN [' + @db + N'].sys.tables t ON t.object_id = c.object_id
    JOIN [' + @db + N'].sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = N''dbo'';';
    EXEC sp_executesql @sql, N'@side CHAR(1)', @side = @side;

    SET @sql = N'
    INSERT INTO #Fk (Side, ParentTable, FkName, ParentCols, RefTable, DeleteAction)
    SELECT @side, pt.name, fk.name,
           STUFF((SELECT N'','' + pc.name
                  FROM [' + @db + N'].sys.foreign_key_columns fkc
                  JOIN [' + @db + N'].sys.columns pc
                    ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
                  WHERE fkc.constraint_object_id = fk.object_id
                  ORDER BY fkc.constraint_column_id
                  FOR XML PATH(N'''')), 1, 1, N''''),
           rt.name, fk.delete_referential_action_desc
    FROM [' + @db + N'].sys.foreign_keys fk
    JOIN [' + @db + N'].sys.tables pt ON pt.object_id = fk.parent_object_id
    JOIN [' + @db + N'].sys.tables rt ON rt.object_id = fk.referenced_object_id
    JOIN [' + @db + N'].sys.schemas s ON s.schema_id = pt.schema_id
    WHERE s.name = N''dbo'';';
    EXEC sp_executesql @sql, N'@side CHAR(1)', @side = @side;

    SET @sql = N'
    INSERT INTO #Idx (Side, TableName, IndexName, IsUnique, IsPrimaryKey, IsUniqueConstraint, HasFilter, FilterDefinition, KeyCols, IncludeCols)
    SELECT @side, t.name, i.name, i.is_unique, i.is_primary_key, i.is_unique_constraint, i.has_filter,
           UPPER(REPLACE(REPLACE(ISNULL(i.filter_definition, N''''), N''['', N''''), N'']'', N'''')),
           STUFF((SELECT N'','' + c.name
                  FROM [' + @db + N'].sys.index_columns ic
                  JOIN [' + @db + N'].sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0
                  ORDER BY ic.key_ordinal
                  FOR XML PATH(N'''')), 1, 1, N''''),
           ISNULL(STUFF((SELECT N'','' + c.name
                  FROM [' + @db + N'].sys.index_columns ic
                  JOIN [' + @db + N'].sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1
                  ORDER BY ic.index_column_id
                  FOR XML PATH(N'''')), 1, 1, N''''), N'''')
    FROM [' + @db + N'].sys.indexes i
    JOIN [' + @db + N'].sys.tables t ON t.object_id = i.object_id
    JOIN [' + @db + N'].sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = N''dbo'' AND i.name IS NOT NULL;';
    EXEC sp_executesql @sql, N'@side CHAR(1)', @side = @side;

    SET @sql = N'
    INSERT INTO #Ck (Side, TableName, CkName, Definition)
    SELECT @side, t.name, cc.name,
           UPPER(REPLACE(REPLACE(REPLACE(REPLACE(cc.definition, N''['', N''''), N'']'', N''''), N'' '', N''''), N''('', N''(''))
    FROM [' + @db + N'].sys.check_constraints cc
    JOIN [' + @db + N'].sys.tables t ON t.object_id = cc.parent_object_id
    JOIN [' + @db + N'].sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = N''dbo'';';
    EXEC sp_executesql @sql, N'@side CHAR(1)', @side = @side;

    SET @sql = N'
    INSERT INTO #Df (Side, TableName, DfName, ColumnName, Definition)
    SELECT @side, t.name, dc.name, c.name, dc.definition
    FROM [' + @db + N'].sys.default_constraints dc
    JOIN [' + @db + N'].sys.tables t ON t.object_id = dc.parent_object_id
    JOIN [' + @db + N'].sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
    JOIN [' + @db + N'].sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = N''dbo'';';
    EXEC sp_executesql @sql, N'@side CHAR(1)', @side = @side;

    FETCH NEXT FROM c INTO @side, @db;
END
CLOSE c;
DEALLOCATE c;

-- EF Core 迁移会额外创建 __EFMigrationsHistory 历史表，它不属于 R3.1 业务基线，比对前排除。
DELETE FROM #Tbl WHERE TableName = N'__EFMigrationsHistory';
DELETE FROM #Col WHERE TableName = N'__EFMigrationsHistory';
DELETE FROM #Fk  WHERE ParentTable = N'__EFMigrationsHistory';
DELETE FROM #Idx WHERE TableName = N'__EFMigrationsHistory';
DELETE FROM #Ck  WHERE TableName = N'__EFMigrationsHistory';
DELETE FROM #Df  WHERE TableName = N'__EFMigrationsHistory';

PRINT '=== 1. 表集合差异 ===';
SELECT COALESCE(b.TableName, m.TableName) AS TableName,
       CASE WHEN b.TableName IS NULL THEN N'仅模型有' ELSE N'仅基线有' END AS Diff
FROM (SELECT TableName FROM #Tbl WHERE Side = 'B') b
FULL JOIN (SELECT TableName FROM #Tbl WHERE Side = 'M') m ON b.TableName = m.TableName
WHERE b.TableName IS NULL OR m.TableName IS NULL
ORDER BY TableName;

PRINT '=== 2. 列级差异 ===';
SELECT COALESCE(b.TableName, m.TableName) AS TableName,
       COALESCE(b.ColumnName, m.ColumnName) AS ColumnName,
       CASE WHEN b.ColumnName IS NULL THEN N'仅模型有'
            WHEN m.ColumnName IS NULL THEN N'仅基线有'
            ELSE N'定义不一致' END AS Diff,
       b.TypeName AS BaseType, m.TypeName AS ModelType,
       b.IsNullable AS BaseNullable, m.IsNullable AS ModelNullable,
       b.IsIdentity AS BaseIdentity, m.IsIdentity AS ModelIdentity
FROM (SELECT * FROM #Col WHERE Side = 'B') b
FULL JOIN (SELECT * FROM #Col WHERE Side = 'M') m
    ON b.TableName = m.TableName AND b.ColumnName = m.ColumnName
WHERE b.ColumnName IS NULL OR m.ColumnName IS NULL
   OR b.TypeName <> m.TypeName
   OR b.IsNullable <> m.IsNullable
   OR b.IsIdentity <> m.IsIdentity
ORDER BY TableName, ColumnName;

PRINT '=== 3. 外键差异 ===';
SELECT COALESCE(b.ParentTable, m.ParentTable) AS ParentTable,
       COALESCE(b.FkName, m.FkName) AS FkName,
       CASE WHEN b.FkName IS NULL THEN N'仅模型有'
            WHEN m.FkName IS NULL THEN N'仅基线有'
            ELSE N'定义不一致' END AS Diff,
       b.ParentCols AS BaseCols, m.ParentCols AS ModelCols,
       b.RefTable AS BaseRef, m.RefTable AS ModelRef,
       b.DeleteAction AS BaseDelete, m.DeleteAction AS ModelDelete
FROM (SELECT * FROM #Fk WHERE Side = 'B') b
FULL JOIN (SELECT * FROM #Fk WHERE Side = 'M') m
    ON b.ParentTable = m.ParentTable AND b.ParentCols = m.ParentCols AND b.RefTable = m.RefTable
WHERE b.FkName IS NULL OR m.FkName IS NULL
   OR b.FkName <> m.FkName
   OR b.DeleteAction <> m.DeleteAction
ORDER BY ParentTable, FkName;

PRINT '=== 4. 索引差异 ===';
SELECT COALESCE(b.TableName, m.TableName) AS TableName,
       COALESCE(b.IndexName, m.IndexName) AS IndexName,
       CASE WHEN b.IndexName IS NULL THEN N'仅模型有'
            WHEN m.IndexName IS NULL THEN N'仅基线有'
            ELSE N'定义不一致' END AS Diff,
       b.KeyCols AS BaseKeyCols, m.KeyCols AS ModelKeyCols,
       b.IsUnique AS BaseUnique, m.IsUnique AS ModelUnique,
       b.HasFilter AS BaseHasFilter, m.HasFilter AS ModelHasFilter,
       b.FilterDefinition AS BaseFilter, m.FilterDefinition AS ModelFilter,
       b.IncludeCols AS BaseInclude, m.IncludeCols AS ModelInclude
FROM (SELECT * FROM #Idx WHERE Side = 'B') b
FULL JOIN (SELECT * FROM #Idx WHERE Side = 'M') m
    ON b.TableName = m.TableName AND b.IndexName = m.IndexName
WHERE b.IndexName IS NULL OR m.IndexName IS NULL
   OR b.KeyCols <> m.KeyCols
   OR b.IsUnique <> m.IsUnique
   OR b.IsPrimaryKey <> m.IsPrimaryKey
   OR b.IsUniqueConstraint <> m.IsUniqueConstraint
   OR b.HasFilter <> m.HasFilter
   OR ISNULL(b.FilterDefinition, N'') <> ISNULL(m.FilterDefinition, N'')
   OR ISNULL(b.IncludeCols, N'') <> ISNULL(m.IncludeCols, N'')
ORDER BY TableName, IndexName;

PRINT '=== 5. CHECK 约束差异 ===';
SELECT COALESCE(b.TableName, m.TableName) AS TableName,
       COALESCE(b.CkName, m.CkName) AS CkName,
       CASE WHEN b.CkName IS NULL THEN N'仅模型有'
            WHEN m.CkName IS NULL THEN N'仅基线有'
            ELSE N'表达式不一致' END AS Diff,
       b.Definition AS BaseDefinition, m.Definition AS ModelDefinition
FROM (SELECT * FROM #Ck WHERE Side = 'B') b
FULL JOIN (SELECT * FROM #Ck WHERE Side = 'M') m
    ON b.TableName = m.TableName AND b.CkName = m.CkName
WHERE b.CkName IS NULL OR m.CkName IS NULL OR b.Definition <> m.Definition
ORDER BY TableName, CkName;

PRINT '=== 6. 差异计数汇总（不含默认约束） ===';
SELECT
    (SELECT COUNT(*) FROM (SELECT TableName FROM #Tbl WHERE Side='B') b
     FULL JOIN (SELECT TableName FROM #Tbl WHERE Side='M') m ON b.TableName=m.TableName
     WHERE b.TableName IS NULL OR m.TableName IS NULL) AS TableDiff,
    (SELECT COUNT(*) FROM (SELECT * FROM #Col WHERE Side='B') b
     FULL JOIN (SELECT * FROM #Col WHERE Side='M') m ON b.TableName=m.TableName AND b.ColumnName=m.ColumnName
     WHERE b.ColumnName IS NULL OR m.ColumnName IS NULL OR b.TypeName<>m.TypeName
        OR b.IsNullable<>m.IsNullable OR b.IsIdentity<>m.IsIdentity) AS ColumnDiff,
    (SELECT COUNT(*) FROM (SELECT * FROM #Fk WHERE Side='B') b
     FULL JOIN (SELECT * FROM #Fk WHERE Side='M') m
       ON b.ParentTable=m.ParentTable AND b.ParentCols=m.ParentCols AND b.RefTable=m.RefTable
     WHERE b.FkName IS NULL OR m.FkName IS NULL OR b.FkName<>m.FkName OR b.DeleteAction<>m.DeleteAction) AS ForeignKeyDiff,
    (SELECT COUNT(*) FROM (SELECT * FROM #Idx WHERE Side='B') b
     FULL JOIN (SELECT * FROM #Idx WHERE Side='M') m ON b.TableName=m.TableName AND b.IndexName=m.IndexName
     WHERE b.IndexName IS NULL OR m.IndexName IS NULL OR b.KeyCols<>m.KeyCols OR b.IsUnique<>m.IsUnique
        OR b.IsPrimaryKey<>m.IsPrimaryKey OR b.IsUniqueConstraint<>m.IsUniqueConstraint
        OR b.HasFilter<>m.HasFilter
        OR ISNULL(b.FilterDefinition,N'')<>ISNULL(m.FilterDefinition,N'')
        OR ISNULL(b.IncludeCols,N'')<>ISNULL(m.IncludeCols,N'')) AS IndexDiff,
    (SELECT COUNT(*) FROM (SELECT * FROM #Ck WHERE Side='B') b
     FULL JOIN (SELECT * FROM #Ck WHERE Side='M') m ON b.TableName=m.TableName AND b.CkName=m.CkName
     WHERE b.CkName IS NULL OR m.CkName IS NULL OR b.Definition<>m.Definition) AS CheckDiff;

PRINT '=== 7. 默认值约束对照（仅供参考，EF 不生成命名默认约束） ===';
SELECT COALESCE(b.TableName, m.TableName) AS TableName,
       COALESCE(b.ColumnName, m.ColumnName) AS ColumnName,
       b.DfName AS BaseDfName, b.Definition AS BaseDefinition,
       m.DfName AS ModelDfName, m.Definition AS ModelDefinition
FROM (SELECT * FROM #Df WHERE Side = 'B') b
FULL JOIN (SELECT * FROM #Df WHERE Side = 'M') m
    ON b.TableName = m.TableName AND b.ColumnName = m.ColumnName
WHERE b.DfName IS NULL OR m.DfName IS NULL OR ISNULL(b.Definition, N'') <> ISNULL(m.Definition, N'')
ORDER BY TableName, ColumnName;

PRINT '=== 8. 对象计数对照 ===';
SELECT Side,
       (SELECT COUNT(*) FROM #Tbl x WHERE x.Side = s.Side) AS Tables,
       (SELECT COUNT(*) FROM #Col x WHERE x.Side = s.Side) AS Columns,
       (SELECT COUNT(*) FROM #Fk x WHERE x.Side = s.Side) AS ForeignKeys,
       (SELECT COUNT(*) FROM #Idx x WHERE x.Side = s.Side) AS Indexes,
       (SELECT COUNT(*) FROM #Ck x WHERE x.Side = s.Side) AS CheckConstraints,
       (SELECT COUNT(*) FROM #Df x WHERE x.Side = s.Side) AS DefaultConstraints
FROM (SELECT 'B' AS Side UNION ALL SELECT 'M') s;
