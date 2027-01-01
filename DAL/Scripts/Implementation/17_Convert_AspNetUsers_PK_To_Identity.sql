-- =============================================
-- 17_Convert_AspNetUsers_PK_To_Identity.sql
-- =============================================
-- Purpose: Convert AspNetUsers.Id from NVARCHAR to INT IDENTITY
-- Changes: 
--   1. Drop all foreign key constraints referencing AspNetUsers.Id
--   2. Create temporary mapping table for old Id -> new Id
--   3. Add new INT IDENTITY column
--   4. Update all referencing tables with new Id values
--   5. Drop old Id column and rename new column
--   6. Recreate primary key and foreign key constraints
-- Warning: This is a destructive operation. Backup your database before running!

USE [royapajo_ClinicData]
GO

-- =============================================
-- 1. DROP FOREIGN KEY CONSTRAINTS
-- =============================================

-- Drop FK_AspNetUserClaims_AspNetUsers_UserId
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserClaims_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserClaims] DROP CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId];
    PRINT 'Dropped foreign key constraint: FK_AspNetUserClaims_AspNetUsers_UserId';
END
GO

-- Drop FK_AspNetUserLogins_AspNetUsers_UserId
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserLogins_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserLogins] DROP CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId];
    PRINT 'Dropped foreign key constraint: FK_AspNetUserLogins_AspNetUsers_UserId';
END
GO

-- Drop FK_AspNetUserRoles_AspNetUsers_UserId
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserRoles_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserRoles] DROP CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId];
    PRINT 'Dropped foreign key constraint: FK_AspNetUserRoles_AspNetUsers_UserId';
END
GO

-- Drop FK_AspNetUserTokens_AspNetUsers_UserId
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserTokens_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserTokens] DROP CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId];
    PRINT 'Dropped foreign key constraint: FK_AspNetUserTokens_AspNetUsers_UserId';
END
GO

-- =============================================
-- 2. DROP PRIMARY KEY CONSTRAINT
-- =============================================

IF EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'PK_AspNetUsers')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] DROP CONSTRAINT [PK_AspNetUsers];
    PRINT 'Dropped primary key constraint: PK_AspNetUsers';
END
GO

-- =============================================
-- 3. CREATE TEMPORARY MAPPING TABLE
-- =============================================

-- Create temporary table to store old Id -> new Id mapping
IF OBJECT_ID('tempdb..#UserIdMapping') IS NOT NULL
    DROP TABLE #UserIdMapping;
GO

CREATE TABLE #UserIdMapping
(
    OldId NVARCHAR(900) NOT NULL,
    NewId INT NOT NULL,
    PRIMARY KEY (OldId)
);
GO

-- Populate mapping table with sequential IDs
INSERT INTO #UserIdMapping (OldId, NewId)
SELECT 
    [Id] AS OldId,
    ROW_NUMBER() OVER (ORDER BY [Id]) AS NewId
FROM [dbo].[AspNetUsers];
GO

PRINT 'Created user ID mapping table with ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + ' records';
GO

-- =============================================
-- 4. ADD NEW INT IDENTITY COLUMN
-- =============================================

-- Add new IdNew column as INT IDENTITY
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUsers') AND name = 'IdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] ADD [IdNew] INT IDENTITY(1,1) NOT NULL;
    PRINT 'Added new IdNew column as INT IDENTITY';
END
GO

-- Populate IdNew with sequential values based on mapping
UPDATE u
SET u.IdNew = m.NewId
FROM [dbo].[AspNetUsers] u
INNER JOIN #UserIdMapping m ON u.Id = m.OldId;
GO

PRINT 'Populated IdNew column with sequential values';
GO

-- =============================================
-- 5. UPDATE REFERENCING TABLES (Add temporary INT columns)
-- =============================================

-- Add temporary INT columns to referencing tables
-- AspNetUserClaims
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserClaims')
   AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserClaims') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserClaims] ADD [UserIdNew] INT NULL;
    PRINT 'Added UserIdNew column to AspNetUserClaims';
END
GO

-- AspNetUserLogins
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserLogins')
   AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserLogins') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserLogins] ADD [UserIdNew] INT NULL;
    PRINT 'Added UserIdNew column to AspNetUserLogins';
END
GO

-- AspNetUserRoles
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserRoles')
   AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserRoles') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserRoles] ADD [UserIdNew] INT NULL;
    PRINT 'Added UserIdNew column to AspNetUserRoles';
END
GO

-- AspNetUserTokens
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserTokens')
   AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserTokens') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserTokens] ADD [UserIdNew] INT NULL;
    PRINT 'Added UserIdNew column to AspNetUserTokens';
END
GO

-- AuditLogs
IF EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs')
   AND EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AuditLogs') AND name = 'UserId')
   AND NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AuditLogs') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AuditLogs] ADD [UserIdNew] INT NULL;
    PRINT 'Added UserIdNew column to AuditLogs';
END
GO

-- Populate temporary columns with new INT values
-- AspNetUserClaims
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserClaims') AND name = 'UserIdNew')
BEGIN
    UPDATE uc
    SET uc.UserIdNew = m.NewId
    FROM [dbo].[AspNetUserClaims] uc
    INNER JOIN #UserIdMapping m ON uc.UserId = m.OldId;
    
    PRINT 'Updated AspNetUserClaims.UserIdNew: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + ' records';
END
GO

-- AspNetUserLogins
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserLogins') AND name = 'UserIdNew')
BEGIN
    UPDATE ul
    SET ul.UserIdNew = m.NewId
    FROM [dbo].[AspNetUserLogins] ul
    INNER JOIN #UserIdMapping m ON ul.UserId = m.OldId;
    
    PRINT 'Updated AspNetUserLogins.UserIdNew: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + ' records';
END
GO

-- AspNetUserRoles
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserRoles') AND name = 'UserIdNew')
BEGIN
    UPDATE ur
    SET ur.UserIdNew = m.NewId
    FROM [dbo].[AspNetUserRoles] ur
    INNER JOIN #UserIdMapping m ON ur.UserId = m.OldId;
    
    PRINT 'Updated AspNetUserRoles.UserIdNew: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + ' records';
END
GO

-- AspNetUserTokens
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserTokens') AND name = 'UserIdNew')
BEGIN
    UPDATE ut
    SET ut.UserIdNew = m.NewId
    FROM [dbo].[AspNetUserTokens] ut
    INNER JOIN #UserIdMapping m ON ut.UserId = m.OldId;
    
    PRINT 'Updated AspNetUserTokens.UserIdNew: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + ' records';
END
GO

-- AuditLogs
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AuditLogs') AND name = 'UserIdNew')
BEGIN
    UPDATE al
    SET al.UserIdNew = m.NewId
    FROM [dbo].[AuditLogs] al
    INNER JOIN #UserIdMapping m ON al.UserId = m.OldId
    WHERE al.UserId IS NOT NULL;
    
    PRINT 'Updated AuditLogs.UserIdNew: ' + CAST(@@ROWCOUNT AS NVARCHAR(10)) + ' records';
END
GO

-- =============================================
-- 6. DROP OLD ID COLUMN AND RENAME NEW COLUMN
-- =============================================

-- Drop old Id column
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUsers') AND name = 'Id')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] DROP COLUMN [Id];
    PRINT 'Dropped old Id column';
END
GO

-- Rename IdNew to Id
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUsers') AND name = 'IdNew')
BEGIN
    EXEC sp_rename '[dbo].[AspNetUsers].[IdNew]', 'Id', 'COLUMN';
    PRINT 'Renamed IdNew to Id';
END
GO

-- =============================================
-- 7. RECREATE PRIMARY KEY
-- =============================================

IF NOT EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'PK_AspNetUsers')
BEGIN
    ALTER TABLE [dbo].[AspNetUsers] 
    ADD CONSTRAINT [PK_AspNetUsers] PRIMARY KEY CLUSTERED ([Id] ASC);
    PRINT 'Recreated primary key constraint: PK_AspNetUsers';
END
GO

-- =============================================
-- 8. REPLACE OLD COLUMNS WITH NEW INT COLUMNS
-- =============================================

-- AspNetUserClaims: Drop old UserId, rename UserIdNew to UserId
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserClaims') AND name = 'UserIdNew')
BEGIN
    -- Drop old UserId column
    ALTER TABLE [dbo].[AspNetUserClaims] DROP COLUMN [UserId];
    -- Rename UserIdNew to UserId
    EXEC sp_rename '[dbo].[AspNetUserClaims].[UserIdNew]', 'UserId', 'COLUMN';
    -- Make it NOT NULL
    ALTER TABLE [dbo].[AspNetUserClaims] ALTER COLUMN [UserId] INT NOT NULL;
    PRINT 'Replaced AspNetUserClaims.UserId with INT column';
END
GO

-- AspNetUserLogins: Drop old UserId, rename UserIdNew to UserId
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserLogins') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserLogins] DROP COLUMN [UserId];
    EXEC sp_rename '[dbo].[AspNetUserLogins].[UserIdNew]', 'UserId', 'COLUMN';
    ALTER TABLE [dbo].[AspNetUserLogins] ALTER COLUMN [UserId] INT NOT NULL;
    PRINT 'Replaced AspNetUserLogins.UserId with INT column';
END
GO

-- AspNetUserRoles: Drop old UserId, rename UserIdNew to UserId
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserRoles') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserRoles] DROP COLUMN [UserId];
    EXEC sp_rename '[dbo].[AspNetUserRoles].[UserIdNew]', 'UserId', 'COLUMN';
    ALTER TABLE [dbo].[AspNetUserRoles] ALTER COLUMN [UserId] INT NOT NULL;
    PRINT 'Replaced AspNetUserRoles.UserId with INT column';
END
GO

-- AspNetUserTokens: Drop old UserId, rename UserIdNew to UserId
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AspNetUserTokens') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AspNetUserTokens] DROP COLUMN [UserId];
    EXEC sp_rename '[dbo].[AspNetUserTokens].[UserIdNew]', 'UserId', 'COLUMN';
    ALTER TABLE [dbo].[AspNetUserTokens] ALTER COLUMN [UserId] INT NOT NULL;
    PRINT 'Replaced AspNetUserTokens.UserId with INT column';
END
GO

-- AuditLogs: Drop old UserId, rename UserIdNew to UserId (nullable)
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.AuditLogs') AND name = 'UserIdNew')
BEGIN
    ALTER TABLE [dbo].[AuditLogs] DROP COLUMN [UserId];
    EXEC sp_rename '[dbo].[AuditLogs].[UserIdNew]', 'UserId', 'COLUMN';
    -- Keep it nullable for AuditLogs
    PRINT 'Replaced AuditLogs.UserId with INT column (nullable)';
END
GO

-- =============================================
-- 9. RECREATE FOREIGN KEY CONSTRAINTS
-- =============================================

-- Recreate FK_AspNetUserClaims_AspNetUsers_UserId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserClaims_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserClaims] 
    WITH CHECK ADD CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] 
    FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
    
    ALTER TABLE [dbo].[AspNetUserClaims] CHECK CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId];
    PRINT 'Recreated foreign key constraint: FK_AspNetUserClaims_AspNetUsers_UserId';
END
GO

-- Recreate FK_AspNetUserLogins_AspNetUsers_UserId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserLogins_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserLogins] 
    WITH CHECK ADD CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] 
    FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
    
    ALTER TABLE [dbo].[AspNetUserLogins] CHECK CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId];
    PRINT 'Recreated foreign key constraint: FK_AspNetUserLogins_AspNetUsers_UserId';
END
GO

-- Recreate FK_AspNetUserRoles_AspNetUsers_UserId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserRoles_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserRoles] 
    WITH CHECK ADD CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] 
    FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
    
    ALTER TABLE [dbo].[AspNetUserRoles] CHECK CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId];
    PRINT 'Recreated foreign key constraint: FK_AspNetUserRoles_AspNetUsers_UserId';
END
GO

-- Recreate FK_AspNetUserTokens_AspNetUsers_UserId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserTokens_AspNetUsers_UserId')
BEGIN
    ALTER TABLE [dbo].[AspNetUserTokens] 
    WITH CHECK ADD CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] 
    FOREIGN KEY([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE;
    
    ALTER TABLE [dbo].[AspNetUserTokens] CHECK CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId];
    PRINT 'Recreated foreign key constraint: FK_AspNetUserTokens_AspNetUsers_UserId';
END
GO

-- =============================================
-- 10. CLEANUP TEMPORARY TABLE
-- =============================================

IF OBJECT_ID('tempdb..#UserIdMapping') IS NOT NULL
    DROP TABLE #UserIdMapping;
GO

-- =============================================
-- 11. VERIFY CHANGES
-- =============================================
PRINT '';
PRINT '=============================================';
PRINT 'Verification Summary:';
PRINT '=============================================';

-- Check if Id column is now INT IDENTITY
DECLARE @IsIdentity BIT = 0;
DECLARE @DataType NVARCHAR(50) = '';

SELECT 
    @IsIdentity = CASE WHEN is_identity = 1 THEN 1 ELSE 0 END,
    @DataType = TYPE_NAME(system_type_id)
FROM sys.columns 
WHERE object_id = OBJECT_ID('dbo.AspNetUsers') AND name = 'Id';

IF @IsIdentity = 1 AND @DataType = 'int'
    PRINT '✓ AspNetUsers.Id is now INT IDENTITY';
ELSE
    PRINT '✗ AspNetUsers.Id conversion failed (Type: ' + @DataType + ', Identity: ' + CAST(@IsIdentity AS NVARCHAR(1)) + ')';

-- Check foreign key constraints
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserClaims_AspNetUsers_UserId')
    PRINT '✓ FK_AspNetUserClaims_AspNetUsers_UserId exists';
ELSE
    PRINT '✗ FK_AspNetUserClaims_AspNetUsers_UserId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserLogins_AspNetUsers_UserId')
    PRINT '✓ FK_AspNetUserLogins_AspNetUsers_UserId exists';
ELSE
    PRINT '✗ FK_AspNetUserLogins_AspNetUsers_UserId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserRoles_AspNetUsers_UserId')
    PRINT '✓ FK_AspNetUserRoles_AspNetUsers_UserId exists';
ELSE
    PRINT '✗ FK_AspNetUserRoles_AspNetUsers_UserId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AspNetUserTokens_AspNetUsers_UserId')
    PRINT '✓ FK_AspNetUserTokens_AspNetUsers_UserId exists';
ELSE
    PRINT '✗ FK_AspNetUserTokens_AspNetUsers_UserId missing';

-- Check primary key
IF EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'PK_AspNetUsers')
    PRINT '✓ PK_AspNetUsers primary key exists';
ELSE
    PRINT '✗ PK_AspNetUsers primary key missing';

PRINT '';
PRINT '=============================================';
PRINT 'Script execution completed.';
PRINT '=============================================';
PRINT '';
PRINT 'IMPORTANT: After running this script, you must update your Entity Framework models';
PRINT 'and application code to use INT instead of string for user IDs.';
PRINT '';
GO

