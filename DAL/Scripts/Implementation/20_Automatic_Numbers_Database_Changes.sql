-- =============================================
-- Script: 20_Automatic_Numbers_Database_Changes.sql
-- Lets the database number new visits, departments, positions and bank accounts.
-- Before this, the app sent 0 as the number and only the first new record could be saved.
-- Existing rows and numbers are not changed. Safe to run more than once.
-- =============================================
SET NOCOUNT ON;

DECLARE @columns TABLE ([TableName] sysname, [ColumnName] sysname, [TypeName] sysname);
INSERT INTO @columns VALUES
    ('Visits', 'VisitId', 'bigint'),
    ('Departments', 'DepartmentId', 'bigint'),
    ('Positions', 'Id', 'int'),
    ('BankAccounts', 'Id', 'int');

DECLARE @table sysname, @column sysname, @type sysname, @next bigint, @sql nvarchar(max);
DECLARE todo CURSOR LOCAL FAST_FORWARD FOR
    SELECT c.[TableName], c.[ColumnName], c.[TypeName]
    FROM @columns c
    JOIN sys.columns s ON s.[object_id] = OBJECT_ID('dbo.' + c.[TableName]) AND s.[name] = c.[ColumnName]
    WHERE s.[is_identity] = 0 AND s.[default_object_id] = 0;
OPEN todo;
FETCH NEXT FROM todo INTO @table, @column, @type;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'SELECT @next = ISNULL(MAX(' + QUOTENAME(@column) + N'), 0) + 1 FROM [dbo].' + QUOTENAME(@table);
    EXEC sp_executesql @sql, N'@next bigint OUTPUT', @next = @next OUTPUT;

    SET @sql = N'CREATE SEQUENCE [dbo].' + QUOTENAME(@table + N'_Numbers') + N' AS ' + @type
        + N' START WITH ' + CAST(@next AS nvarchar(20)) + N' INCREMENT BY 1;';
    EXEC sp_executesql @sql;

    SET @sql = N'ALTER TABLE [dbo].' + QUOTENAME(@table) + N' ADD CONSTRAINT ' + QUOTENAME(N'DF_' + @table + N'_Number')
        + N' DEFAULT (NEXT VALUE FOR [dbo].' + QUOTENAME(@table + N'_Numbers') + N') FOR ' + QUOTENAME(@column) + N';';
    EXEC sp_executesql @sql;

    FETCH NEXT FROM todo INTO @table, @column, @type;
END
CLOSE todo;
DEALLOCATE todo;
GO
