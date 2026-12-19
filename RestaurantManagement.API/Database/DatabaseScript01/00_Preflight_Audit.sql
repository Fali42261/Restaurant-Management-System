/*
    swapDigitDb - read-only database preflight audit
    ------------------------------------------------
    Purpose:
      1. Capture the installed schema before any migration is prepared.
      2. Report tables, columns, data types, identity/nullability, keys,
         indexes and stored procedures.
      3. Report duplicate-data blockers for the intended unique indexes.

    SAFETY:
      - READ ONLY. No CREATE, ALTER, INSERT, UPDATE, DELETE or DROP.
      - Does not change application data or database objects.
      - Run in SSMS against the existing swapDigitDb database.
*/
USE [swapDigitDb];
GO
SET NOCOUNT ON;
GO

SELECT
    DB_NAME() AS DatabaseName,
    compatibility_level,
    collation_name,
    state_desc
FROM sys.databases
WHERE name = DB_NAME();
GO

/* 1. Installed tables and columns (complete schema snapshot). */
SELECT
    s.name AS SchemaName,
    t.name AS TableName,
    c.column_id AS ColumnOrder,
    c.name AS ColumnName,
    TYPE_NAME(c.user_type_id) AS DataType,
    CASE
        WHEN TYPE_NAME(c.user_type_id) IN (N'nvarchar',N'nchar',N'varchar',N'char',N'varbinary',N'binary')
            THEN CASE WHEN c.max_length = -1 THEN N'MAX'
                      WHEN TYPE_NAME(c.user_type_id) IN (N'nvarchar',N'nchar') THEN CONVERT(NVARCHAR(20),c.max_length/2)
                      ELSE CONVERT(NVARCHAR(20),c.max_length) END
        WHEN TYPE_NAME(c.user_type_id) IN (N'decimal',N'numeric')
            THEN CONCAT(c.precision,N',',c.scale)
        ELSE NULL
    END AS TypeLength,
    c.is_nullable AS IsNullable,
    c.is_identity AS IsIdentity,
    dc.definition AS DefaultDefinition,
    cc.definition AS ComputedDefinition
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id=t.schema_id
JOIN sys.columns c ON c.object_id=t.object_id
JOIN sys.types ty ON ty.user_type_id=c.user_type_id
LEFT JOIN sys.default_constraints dc
    ON dc.parent_object_id=c.object_id AND dc.parent_column_id=c.column_id
LEFT JOIN sys.computed_columns cc
    ON cc.object_id=c.object_id AND cc.column_id=c.column_id
WHERE t.is_ms_shipped=0
ORDER BY s.name,t.name,c.column_id;
GO

/* 2. Primary keys, unique constraints and foreign keys. */
SELECT
    t.name AS TableName,
    kc.name AS ConstraintName,
    kc.type_desc AS ConstraintType,
    STRING_AGG(c.name,N', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS KeyColumns
FROM sys.key_constraints kc
JOIN sys.tables t ON t.object_id=kc.parent_object_id
JOIN sys.index_columns ic
    ON ic.object_id=kc.parent_object_id AND ic.index_id=kc.unique_index_id
JOIN sys.columns c
    ON c.object_id=ic.object_id AND c.column_id=ic.column_id
GROUP BY t.name,kc.name,kc.type_desc
ORDER BY t.name,kc.name;

SELECT
    fk.name AS ForeignKeyName,
    OBJECT_SCHEMA_NAME(fk.parent_object_id) AS ParentSchema,
    OBJECT_NAME(fk.parent_object_id) AS ParentTable,
    pc.name AS ParentColumn,
    OBJECT_SCHEMA_NAME(fk.referenced_object_id) AS ReferencedSchema,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
    rc.name AS ReferencedColumn,
    fk.is_disabled AS IsDisabled,
    fk.is_not_trusted AS IsNotTrusted
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id=fk.object_id
JOIN sys.columns pc ON pc.object_id=fkc.parent_object_id AND pc.column_id=fkc.parent_column_id
JOIN sys.columns rc ON rc.object_id=fkc.referenced_object_id AND rc.column_id=fkc.referenced_column_id
ORDER BY ParentTable,ForeignKeyName;
GO

/* 3. Index inventory, including filters and uniqueness. */
SELECT
    t.name AS TableName,
    i.name AS IndexName,
    i.type_desc AS IndexType,
    i.is_primary_key AS IsPrimaryKey,
    i.is_unique AS IsUnique,
    i.is_disabled AS IsDisabled,
    i.has_filter AS HasFilter,
    i.filter_definition AS FilterDefinition,
    STRING_AGG(c.name,N', ') WITHIN GROUP (ORDER BY ic.key_ordinal,ic.index_column_id) AS IndexColumns
FROM sys.indexes i
JOIN sys.tables t ON t.object_id=i.object_id
LEFT JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
LEFT JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
WHERE i.index_id>0 AND i.is_hypothetical=0
GROUP BY t.name,i.name,i.type_desc,i.is_primary_key,i.is_unique,i.is_disabled,i.has_filter,i.filter_definition
ORDER BY t.name,i.name;
GO

/* 4. Installed stored procedures and their parameter contracts. */
SELECT
    SCHEMA_NAME(p.schema_id) AS SchemaName,
    p.name AS ProcedureName,
    prm.parameter_id AS ParameterOrder,
    prm.name AS ParameterName,
    TYPE_NAME(prm.user_type_id) AS ParameterType,
    prm.max_length AS MaxLengthBytes,
    prm.precision AS PrecisionValue,
    prm.scale AS ScaleValue,
    prm.is_output AS IsOutput
FROM sys.procedures p
LEFT JOIN sys.parameters prm ON prm.object_id=p.object_id
WHERE p.is_ms_shipped=0
ORDER BY SCHEMA_NAME(p.schema_id),p.name,prm.parameter_id;
GO

/* 5. Duplicate-data blockers. Counts only; no personal data is exposed. */
IF OBJECT_ID(N'dbo.Users',N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Users',N'Email') IS NOT NULL
   AND COL_LENGTH(N'dbo.Users',N'IsDeleted') IS NOT NULL
BEGIN
    SELECT N'Active duplicate emails' AS CheckName, COUNT_BIG(*) AS DuplicateGroups
    FROM
    (
        SELECT Email FROM dbo.Users
        WHERE IsDeleted=0
        GROUP BY Email HAVING COUNT_BIG(*)>1
    ) d;
END;

IF OBJECT_ID(N'dbo.Users',N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Users',N'MobileNumber') IS NOT NULL
   AND COL_LENGTH(N'dbo.Users',N'IsDeleted') IS NOT NULL
BEGIN
    SELECT N'Active duplicate mobile numbers' AS CheckName, COUNT_BIG(*) AS DuplicateGroups
    FROM
    (
        SELECT LTRIM(RTRIM(MobileNumber)) AS MobileNumber FROM dbo.Users
        WHERE IsDeleted=0 AND MobileNumber IS NOT NULL
        GROUP BY LTRIM(RTRIM(MobileNumber)) HAVING COUNT_BIG(*)>1
    ) d;
END;

IF OBJECT_ID(N'dbo.Restaurants',N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.Restaurants',N'RestaurantName') IS NOT NULL
   AND COL_LENGTH(N'dbo.Restaurants',N'IsDeleted') IS NOT NULL
BEGIN
    SELECT N'Active duplicate restaurant names' AS CheckName, COUNT_BIG(*) AS DuplicateGroups
    FROM
    (
        SELECT LOWER(LTRIM(RTRIM(RestaurantName))) AS RestaurantName FROM dbo.Restaurants
        WHERE IsDeleted=0
        GROUP BY LOWER(LTRIM(RTRIM(RestaurantName))) HAVING COUNT_BIG(*)>1
    ) d;
END;
GO

PRINT 'Read-only preflight audit completed. No database objects or records were changed.';
GO
