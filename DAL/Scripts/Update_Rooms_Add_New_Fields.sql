-- =============================================
-- Update Rooms table: Add new fields and FKs
-- From model: DAL/Models/Room.cs (lines 28-61)
-- Table: [dbo].[Rooms]
-- FKs: DefaultServiceId -> [dbo].[Services]([ServiceId])
--      ResponsibleEmployeeId -> [dbo].[Employees]([EmployeeId])
-- =============================================

PRINT 'Starting update: Add new fields to [dbo].[Rooms]...';
GO

-- IsActive
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'IsActive')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [IsActive] bit NULL CONSTRAINT [DF_Rooms_IsActive] DEFAULT (1);
    PRINT 'Added column [Rooms].[IsActive] with default 1.';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[IsActive] already exists.';
END
GO

-- DefaultServiceId (FK to Services), DefaultServiceUpdatedAt, DefaultServiceUpdatedBy
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'DefaultServiceId')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [DefaultServiceId] bigint NULL;
    PRINT 'Added column [Rooms].[DefaultServiceId].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[DefaultServiceId] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'DefaultServiceUpdatedAt')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [DefaultServiceUpdatedAt] datetime NULL;
    PRINT 'Added column [Rooms].[DefaultServiceUpdatedAt].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[DefaultServiceUpdatedAt] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'DefaultServiceUpdatedBy')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [DefaultServiceUpdatedBy] bigint NULL;
    PRINT 'Added column [Rooms].[DefaultServiceUpdatedBy].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[DefaultServiceUpdatedBy] already exists.';
END
GO

-- CreatedAt, CreatedBy, UpdatedAt, UpdatedBy
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'CreatedAt')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [CreatedAt] datetime NULL CONSTRAINT [DF_Rooms_CreatedAt] DEFAULT (GETDATE());
    PRINT 'Added column [Rooms].[CreatedAt] with default GETDATE().';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[CreatedAt] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'CreatedBy')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [CreatedBy] bigint NULL;
    PRINT 'Added column [Rooms].[CreatedBy].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[CreatedBy] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'UpdatedAt')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [UpdatedAt] datetime NULL;
    PRINT 'Added column [Rooms].[UpdatedAt].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[UpdatedAt] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'UpdatedBy')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [UpdatedBy] bigint NULL;
    PRINT 'Added column [Rooms].[UpdatedBy].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[UpdatedBy] already exists.';
END
GO

-- ResponsibleEmployeeId (FK to Employees), ResponsibleEmployeeUpdatedAt, ResponsibleEmployeeUpdatedBy
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'ResponsibleEmployeeId')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [ResponsibleEmployeeId] bigint NULL;
    PRINT 'Added column [Rooms].[ResponsibleEmployeeId].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[ResponsibleEmployeeId] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'ResponsibleEmployeeUpdatedAt')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [ResponsibleEmployeeUpdatedAt] datetime NULL;
    PRINT 'Added column [Rooms].[ResponsibleEmployeeUpdatedAt].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[ResponsibleEmployeeUpdatedAt] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'ResponsibleEmployeeUpdatedBy')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD [ResponsibleEmployeeUpdatedBy] bigint NULL;
    PRINT 'Added column [Rooms].[ResponsibleEmployeeUpdatedBy].';
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[ResponsibleEmployeeUpdatedBy] already exists.';
END
GO

-- =============================================
-- Foreign Keys
-- =============================================

-- FK: Rooms.DefaultServiceId -> Services.ServiceId
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Rooms_DefaultService')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD CONSTRAINT [FK_Rooms_DefaultService]
        FOREIGN KEY ([DefaultServiceId]) REFERENCES [dbo].[Services]([ServiceId])
        ON DELETE NO ACTION ON UPDATE NO ACTION;
    PRINT 'Created FK [FK_Rooms_DefaultService] (Rooms.DefaultServiceId -> Services.ServiceId).';
END
ELSE
BEGIN
    PRINT 'FK [FK_Rooms_DefaultService] already exists.';
END
GO

-- FK: Rooms.ResponsibleEmployeeId -> Employees.EmployeeId
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Rooms_ResponsibleEmployee')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD CONSTRAINT [FK_Rooms_ResponsibleEmployee]
        FOREIGN KEY ([ResponsibleEmployeeId]) REFERENCES [dbo].[Employees]([EmployeeId])
        ON DELETE SET NULL ON UPDATE NO ACTION;
    PRINT 'Created FK [FK_Rooms_ResponsibleEmployee] (Rooms.ResponsibleEmployeeId -> Employees.EmployeeId).';
END
ELSE
BEGIN
    PRINT 'FK [FK_Rooms_ResponsibleEmployee] already exists.';
END
GO

-- =============================================
-- Indexes (optional but recommended for FKs)
-- =============================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_DefaultServiceId' AND object_id = OBJECT_ID(N'[dbo].[Rooms]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Rooms_DefaultServiceId] ON [dbo].[Rooms]([DefaultServiceId] ASC);
    PRINT 'Created index [IX_Rooms_DefaultServiceId].';
END
ELSE
BEGIN
    PRINT 'Index [IX_Rooms_DefaultServiceId] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_ResponsibleEmployeeId' AND object_id = OBJECT_ID(N'[dbo].[Rooms]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Rooms_ResponsibleEmployeeId] ON [dbo].[Rooms]([ResponsibleEmployeeId] ASC);
    PRINT 'Created index [IX_Rooms_ResponsibleEmployeeId].';
END
ELSE
BEGIN
    PRINT 'Index [IX_Rooms_ResponsibleEmployeeId] already exists.';
END
GO

PRINT 'Update completed: [dbo].[Rooms] new fields and relationships added.';
GO


