-- =============================================
-- 12_AuditLog_Database_Changes.sql
-- =============================================
-- Purpose: Create centralized audit logging system
-- Changes: Create AuditLogs table with proper indexes
-- Note: NO TRIGGERS - All auditing will be done via C# EF Core interceptor

-- =============================================
-- 1. CREATE AUDITLOGS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AuditLogs' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[AuditLogs](
        [Id] [bigint] IDENTITY(1,1) NOT NULL,
        [EntityType] [nvarchar](100) NOT NULL,
        [EntityId] [nvarchar](100) NOT NULL,
        [Action] [nvarchar](50) NOT NULL,
        [OldValues] [nvarchar](max) NULL,
        [NewValues] [nvarchar](max) NULL,
        [UserId] [nvarchar](450) NULL,
        [UserName] [nvarchar](256) NULL,
        [Timestamp] [datetime2](7) NOT NULL DEFAULT (SYSUTCDATETIME()),
        [TableName] [nvarchar](100) NULL,
        [IPAddress] [nvarchar](45) NULL,
        [SessionId] [nvarchar](100) NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY CLUSTERED ([Id] ASC)
    );

    PRINT 'AuditLogs table created successfully.'
END
ELSE
BEGIN
    PRINT 'AuditLogs table already exists.'
END
GO

-- =============================================
-- 2. CREATE INDEXES FOR PERFORMANCE
-- =============================================

-- Composite index for common queries (EntityType, EntityId, Timestamp)
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_EntityType_EntityId_Timestamp')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_EntityType_EntityId_Timestamp] ON [dbo].[AuditLogs]
    ([EntityType] ASC, [EntityId] ASC, [Timestamp] DESC);
    PRINT 'Index IX_AuditLogs_EntityType_EntityId_Timestamp created.'
END

-- Index for user-based queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_UserId_Timestamp')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_UserId_Timestamp] ON [dbo].[AuditLogs]
    ([UserId] ASC, [Timestamp] DESC);
    PRINT 'Index IX_AuditLogs_UserId_Timestamp created.'
END

-- Index for timestamp-based queries (recent activity)
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_Timestamp')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_Timestamp] ON [dbo].[AuditLogs]
    ([Timestamp] DESC);
    PRINT 'Index IX_AuditLogs_Timestamp created.'
END

-- Index for action-based queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_Action_Timestamp')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_Action_Timestamp] ON [dbo].[AuditLogs]
    ([Action] ASC, [Timestamp] DESC);
    PRINT 'Index IX_AuditLogs_Action_Timestamp created.'
END

-- Index for table name queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AuditLogs_TableName_Timestamp')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_TableName_Timestamp] ON [dbo].[AuditLogs]
    ([TableName] ASC, [Timestamp] DESC);
    PRINT 'Index IX_AuditLogs_TableName_Timestamp created.'
END

-- =============================================
-- 3. ADD EXTENDED PROPERTIES FOR DOCUMENTATION
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.extended_properties WHERE major_id = OBJECT_ID('dbo.AuditLogs') AND minor_id = 0 AND name = 'MS_Description')
BEGIN
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description',
        @value = N'Centralized audit log table for tracking all entity changes. Populated by EF Core SaveChanges interceptor.',
        @level0type = N'SCHEMA', @level0name = 'dbo',
        @level1type = N'TABLE', @level1name = 'AuditLogs';
END

-- Column descriptions
IF NOT EXISTS (SELECT * FROM sys.extended_properties WHERE major_id = OBJECT_ID('dbo.AuditLogs') AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.AuditLogs'), 'EntityType', 'ColumnId') AND name = 'MS_Description')
BEGIN
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description',
        @value = N'The type of entity being audited (e.g., Patient, Appointment, Bill)',
        @level0type = N'SCHEMA', @level0name = 'dbo',
        @level1type = N'TABLE', @level1name = 'AuditLogs',
        @level2type = N'COLUMN', @level2name = 'EntityType';
END

IF NOT EXISTS (SELECT * FROM sys.extended_properties WHERE major_id = OBJECT_ID('dbo.AuditLogs') AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.AuditLogs'), 'EntityId', 'ColumnId') AND name = 'MS_Description')
BEGIN
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description',
        @value = N'The primary key value of the entity being audited',
        @level0type = N'SCHEMA', @level0name = 'dbo',
        @level1type = N'TABLE', @level1name = 'AuditLogs',
        @level2type = N'COLUMN', @level2name = 'EntityId';
END

IF NOT EXISTS (SELECT * FROM sys.extended_properties WHERE major_id = OBJECT_ID('dbo.AuditLogs') AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.AuditLogs'), 'Action', 'ColumnId') AND name = 'MS_Description')
BEGIN
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description',
        @value = N'The type of action performed (Create, Update, Delete)',
        @level0type = N'SCHEMA', @level0name = 'dbo',
        @level1type = N'TABLE', @level1name = 'AuditLogs',
        @level2type = N'COLUMN', @level2name = 'Action';
END

IF NOT EXISTS (SELECT * FROM sys.extended_properties WHERE major_id = OBJECT_ID('dbo.AuditLogs') AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.AuditLogs'), 'OldValues', 'ColumnId') AND name = 'MS_Description')
BEGIN
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description',
        @value = N'JSON representation of the entity values before the change (NULL for Create actions)',
        @level0type = N'SCHEMA', @level0name = 'dbo',
        @level1type = N'TABLE', @level1name = 'AuditLogs',
        @level2type = N'COLUMN', @level2name = 'OldValues';
END

IF NOT EXISTS (SELECT * FROM sys.extended_properties WHERE major_id = OBJECT_ID('dbo.AuditLogs') AND minor_id = COLUMNPROPERTY(OBJECT_ID('dbo.AuditLogs'), 'NewValues', 'ColumnId') AND name = 'MS_Description')
BEGIN
    EXEC sys.sp_addextendedproperty
        @name = N'MS_Description',
        @value = N'JSON representation of the entity values after the change (NULL for Delete actions)',
        @level0type = N'SCHEMA', @level0name = 'dbo',
        @level1type = N'TABLE', @level1name = 'AuditLogs',
        @level2type = N'COLUMN', @level2name = 'NewValues';
END

-- =============================================
-- 4. VERIFY TABLE CREATION
-- =============================================
IF EXISTS (SELECT * FROM sysobjects WHERE name='AuditLogs' AND xtype='U')
BEGIN
    PRINT 'AuditLogs table verification: TABLE EXISTS ✓'

    -- Check if all expected columns exist
    DECLARE @columnCount INT = (
        SELECT COUNT(*)
        FROM sys.columns c
        WHERE c.object_id = OBJECT_ID('dbo.AuditLogs')
        AND c.name IN ('Id', 'EntityType', 'EntityId', 'Action', 'OldValues', 'NewValues', 'UserId', 'UserName', 'Timestamp', 'TableName', 'IPAddress', 'SessionId')
    )

    IF @columnCount = 12
    BEGIN
        PRINT 'AuditLogs table verification: ALL COLUMNS EXIST ✓'
    END
    ELSE
    BEGIN
        PRINT 'AuditLogs table verification: MISSING COLUMNS ✗ - Expected 12, found ' + CAST(@columnCount AS NVARCHAR(10))
    END

    -- Check indexes
    DECLARE @indexCount INT = (
        SELECT COUNT(*)
        FROM sys.indexes i
        WHERE i.object_id = OBJECT_ID('dbo.AuditLogs')
        AND i.name IN ('IX_AuditLogs_EntityType_EntityId_Timestamp', 'IX_AuditLogs_UserId_Timestamp', 'IX_AuditLogs_Timestamp', 'IX_AuditLogs_Action_Timestamp', 'IX_AuditLogs_TableName_Timestamp')
    )

    IF @indexCount = 5
    BEGIN
        PRINT 'AuditLogs table verification: ALL INDEXES EXIST ✓'
    END
    ELSE
    BEGIN
        PRINT 'AuditLogs table verification: MISSING INDEXES ✗ - Expected 5, found ' + CAST(@indexCount AS NVARCHAR(10))
    END
END
ELSE
BEGIN
    PRINT 'AuditLogs table verification: TABLE DOES NOT EXIST ✗'
END

PRINT 'Audit log database changes completed successfully.'
PRINT 'Note: All auditing will be handled by C# EF Core interceptor - no SQL triggers needed.'
GO
