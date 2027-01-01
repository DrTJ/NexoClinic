/* Mark dbo.Rooms.RoomId as IDENTITY(1,1) while preserving data and FKs */
/* SQL Server 2016+ compatible version */
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRAN;

------------------------------------------------------------
-- 1) Capture and drop FKs that reference dbo.Rooms(RoomId)
------------------------------------------------------------
IF OBJECT_ID('tempdb..#RefFKs') IS NOT NULL DROP TABLE #RefFKs;
CREATE TABLE #RefFKs (
  DropSql   nvarchar(max) NOT NULL,
  CreateSql nvarchar(max) NOT NULL,
  FKName    sysname       NOT NULL
);

;WITH fk_cols AS (
  SELECT
    fk.name                                  AS FKName,
    schP.name                                AS ParentSchema,
    tP.name                                  AS ParentTable,
    schR.name                                AS RefSchema,
    tR.name                                  AS RefTable,
    fk.delete_referential_action_desc        AS DeleteAction,
    fk.update_referential_action_desc        AS UpdateAction,
    fkc.constraint_object_id                 AS ConstraintObjectId,
    cP.name                                  AS ParentColumn,
    cR.name                                  AS RefColumn,
    fkc.constraint_column_id                 AS ColOrd
  FROM sys.foreign_keys fk
  JOIN sys.foreign_key_columns fkc
    ON fkc.constraint_object_id = fk.object_id
  JOIN sys.tables tP
    ON tP.object_id = fk.parent_object_id
  JOIN sys.schemas schP
    ON schP.schema_id = tP.schema_id
  JOIN sys.tables tR
    ON tR.object_id = fk.referenced_object_id
  JOIN sys.schemas schR
    ON schR.schema_id = tR.schema_id
  JOIN sys.columns cP
    ON cP.object_id = tP.object_id AND cP.column_id = fkc.parent_column_id
  JOIN sys.columns cR
    ON cR.object_id = tR.object_id AND cR.column_id = fkc.referenced_column_id
  WHERE schR.name = N'dbo'
    AND tR.name  = N'Rooms'
)
, fk_agg AS (
  SELECT
    FKName,
    ParentSchema,
    ParentTable,
    RefSchema,
    RefTable,
    DeleteAction,
    UpdateAction,
    STUFF((
      SELECT N',' + QUOTENAME(ParentColumn)
      FROM fk_cols c2
      WHERE c2.FKName = c1.FKName
      ORDER BY c2.ColOrd
      FOR XML PATH(''), TYPE
    ).value('.', 'nvarchar(max)'), 1, 1, '') AS ParentCols,
    STUFF((
      SELECT N',' + QUOTENAME(RefColumn)
      FROM fk_cols c2
      WHERE c2.FKName = c1.FKName
      ORDER BY c2.ColOrd
      FOR XML PATH(''), TYPE
    ).value('.', 'nvarchar(max)'), 1, 1, '') AS RefCols
  FROM fk_cols c1
  GROUP BY FKName, ParentSchema, ParentTable, RefSchema, RefTable, DeleteAction, UpdateAction
)
INSERT INTO #RefFKs (DropSql, CreateSql, FKName)
SELECT
  N'ALTER TABLE [' + ParentSchema + N'].[' + ParentTable + N'] DROP CONSTRAINT [' + FKName + N'];' AS DropSql,
  N'ALTER TABLE [' + ParentSchema + N'].[' + ParentTable + N'] ADD CONSTRAINT [' + FKName + 
  N'] FOREIGN KEY (' + ParentCols + N') REFERENCES [' + RefSchema + N'].[' + RefTable + 
  N'] (' + RefCols + N') ON DELETE ' + DeleteAction + N' ON UPDATE ' + UpdateAction + N';' AS CreateSql,
  FKName
FROM fk_agg;

-- Drop referencing FKs
DECLARE @sql nvarchar(max);
DECLARE fk_cursor CURSOR FAST_FORWARD FOR SELECT DropSql FROM #RefFKs;
OPEN fk_cursor;
FETCH NEXT FROM fk_cursor INTO @sql;
WHILE @@FETCH_STATUS = 0
BEGIN
  EXEC sp_executesql @sql;
  FETCH NEXT FROM fk_cursor INTO @sql;
END
CLOSE fk_cursor; DEALLOCATE fk_cursor;

------------------------------------------------------------
-- 2) Drop PK on dbo.Rooms (capture name first)
------------------------------------------------------------
DECLARE @pkName sysname;
SELECT @pkName = kc.name
FROM sys.key_constraints kc
JOIN sys.tables t ON t.object_id = kc.parent_object_id
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE kc.[type] = 'PK'
  AND t.name = N'Rooms' AND s.name = N'dbo';

IF @pkName IS NOT NULL
BEGIN
  SET @sql = N'ALTER TABLE [dbo].[Rooms] DROP CONSTRAINT [' + @pkName + N'];';
  EXEC sp_executesql @sql;
END

------------------------------------------------------------
-- 3) Create a new table copy (no data), then rebuild RoomId as IDENTITY
------------------------------------------------------------
IF OBJECT_ID(N'dbo.Rooms_new','U') IS NOT NULL
  DROP TABLE [dbo].[Rooms_new];

-- Create empty clone (schema only, no constraints)
SELECT TOP (0) * INTO [dbo].[Rooms_new] FROM [dbo].[Rooms];

-- Replace RoomId with IDENTITY(1,1)
ALTER TABLE [dbo].[Rooms_new] DROP COLUMN [RoomId];
ALTER TABLE [dbo].[Rooms_new] ADD [RoomId] BIGINT IDENTITY(1,1) NOT NULL;

-- Add PK on RoomId
ALTER TABLE [dbo].[Rooms_new] ADD CONSTRAINT [PK_Rooms] PRIMARY KEY CLUSTERED ([RoomId] ASC);

------------------------------------------------------------
-- 4) Copy data, preserving existing RoomId values
------------------------------------------------------------
-- Build dynamic column list excluding RoomId (SQL 2016 compatible)
DECLARE @cols nvarchar(max) = 
  STUFF((
    SELECT N',[' + name + N']'
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Rooms')
      AND name <> N'RoomId'
    ORDER BY column_id
    FOR XML PATH(''), TYPE
  ).value('.', 'nvarchar(max)'), 1, 1, '');
IF @cols IS NULL SET @cols = N'';

DECLARE @insertSql nvarchar(max) =
N'SET IDENTITY_INSERT [dbo].[Rooms_new] ON;
INSERT INTO [dbo].[Rooms_new] ([RoomId]' +
CASE WHEN LEN(@cols)>0 THEN N',' + @cols ELSE N'' END + N')
SELECT [RoomId]' +
CASE WHEN LEN(@cols)>0 THEN N',' + @cols ELSE N'' END + N'
FROM [dbo].[Rooms];
SET IDENTITY_INSERT [dbo].[Rooms_new] OFF;';

EXEC sp_executesql @insertSql;

------------------------------------------------------------
-- 5) Swap tables
------------------------------------------------------------
DROP TABLE [dbo].[Rooms];
EXEC sp_rename N'dbo.Rooms_new', N'Rooms', N'OBJECT';

------------------------------------------------------------
-- 6) Reseed identity to MAX(RoomId)
------------------------------------------------------------
DECLARE @maxId bigint;
SELECT @maxId = MAX(RoomId) FROM [dbo].[Rooms];
IF @maxId IS NULL SET @maxId = 0;
DBCC CHECKIDENT ('dbo.Rooms', RESEED, @maxId) WITH NO_INFOMSGS;

------------------------------------------------------------
-- 7) Recreate previously dropped FKs
------------------------------------------------------------
DECLARE fk_create CURSOR FAST_FORWARD FOR SELECT CreateSql FROM #RefFKs ORDER BY FKName;
OPEN fk_create;
FETCH NEXT FROM fk_create INTO @sql;
WHILE @@FETCH_STATUS = 0
BEGIN
  EXEC sp_executesql @sql;
  FETCH NEXT FROM fk_create INTO @sql;
END
CLOSE fk_create; DEALLOCATE fk_create;

COMMIT;
PRINT 'RoomId is now IDENTITY(1,1) with data and FKs preserved.';
