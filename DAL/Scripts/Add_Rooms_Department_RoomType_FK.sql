-- =============================================
-- Add Foreign Key relationships for Rooms table
-- Table: [dbo].[Rooms]
-- FKs: DepartmentId -> [dbo].[Departments]([DepartmentId])
--      RoomTypeId -> [dbo].[RoomTypes]([RoomTypeId])
-- =============================================

PRINT 'Starting update: Add FK constraints for [dbo].[Rooms] relationships...';
GO

-- =============================================
-- Step 1: Ensure DepartmentId and RoomTypeId columns exist
-- =============================================

-- Check if DepartmentId column exists
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'DepartmentId')
BEGIN
    PRINT 'ERROR: Column [Rooms].[DepartmentId] does not exist. Please create the column first.';
    RAISERROR('Column [Rooms].[DepartmentId] does not exist.', 16, 1);
    RETURN;
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[DepartmentId] exists.';
END
GO

-- Check if RoomTypeId column exists
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[Rooms]') AND name = N'RoomTypeId')
BEGIN
    PRINT 'ERROR: Column [Rooms].[RoomTypeId] does not exist. Please create the column first.';
    RAISERROR('Column [Rooms].[RoomTypeId] does not exist.', 16, 1);
    RETURN;
END
ELSE
BEGIN
    PRINT 'Column [Rooms].[RoomTypeId] exists.';
END
GO

-- =============================================
-- Step 2: Data Validation - Find orphaned records
-- =============================================

PRINT 'Checking for orphaned DepartmentId values...';
IF EXISTS (
    SELECT r.RoomId, r.DepartmentId 
    FROM [dbo].[Rooms] r 
    LEFT JOIN [dbo].[Departments] d ON r.DepartmentId = d.DepartmentId 
    WHERE d.DepartmentId IS NULL
)
BEGIN
    PRINT 'WARNING: Found rooms with invalid DepartmentId values:';
    SELECT r.RoomId, r.RoomTitle, r.DepartmentId 
    FROM [dbo].[Rooms] r 
    LEFT JOIN [dbo].[Departments] d ON r.DepartmentId = d.DepartmentId 
    WHERE d.DepartmentId IS NULL;
    
    -- Option 1: Update orphaned records to a default department (uncomment if needed)
    -- UPDATE r SET r.DepartmentId = (SELECT TOP 1 DepartmentId FROM [dbo].[Departments])
    -- FROM [dbo].[Rooms] r 
    -- LEFT JOIN [dbo].[Departments] d ON r.DepartmentId = d.DepartmentId 
    -- WHERE d.DepartmentId IS NULL;
    -- PRINT 'Updated orphaned DepartmentId values to default department.';
    
    PRINT 'Please fix orphaned records before running FK creation, or uncomment the UPDATE statement above.';
END
ELSE
BEGIN
    PRINT 'No orphaned DepartmentId values found.';
END
GO

PRINT 'Checking for orphaned RoomTypeId values...';
IF EXISTS (
    SELECT r.RoomId, r.RoomTypeId 
    FROM [dbo].[Rooms] r 
    LEFT JOIN [dbo].[RoomTypes] rt ON r.RoomTypeId = rt.RoomTypeId 
    WHERE rt.RoomTypeId IS NULL
)
BEGIN
    PRINT 'WARNING: Found rooms with invalid RoomTypeId values:';
    SELECT r.RoomId, r.RoomTitle, r.RoomTypeId 
    FROM [dbo].[Rooms] r 
    LEFT JOIN [dbo].[RoomTypes] rt ON r.RoomTypeId = rt.RoomTypeId 
    WHERE rt.RoomTypeId IS NULL;
    
    -- Option 1: Update orphaned records to a default room type (uncomment if needed)
    -- UPDATE r SET r.RoomTypeId = (SELECT TOP 1 RoomTypeId FROM [dbo].[RoomTypes])
    -- FROM [dbo].[Rooms] r 
    -- LEFT JOIN [dbo].[RoomTypes] rt ON r.RoomTypeId = rt.RoomTypeId 
    -- WHERE rt.RoomTypeId IS NULL;
    -- PRINT 'Updated orphaned RoomTypeId values to default room type.';
    
    PRINT 'Please fix orphaned records before running FK creation, or uncomment the UPDATE statement above.';
END
ELSE
BEGIN
    PRINT 'No orphaned RoomTypeId values found.';
END
GO

-- =============================================
-- Step 3: Create Foreign Key Constraints
-- =============================================

-- FK: Rooms.DepartmentId -> Departments.DepartmentId
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Rooms_Departments')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD CONSTRAINT [FK_Rooms_Departments]
        FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments]([DepartmentId])
        ON DELETE NO ACTION ON UPDATE NO ACTION;
    PRINT 'Created FK [FK_Rooms_Departments] (Rooms.DepartmentId -> Departments.DepartmentId).';
END
ELSE
BEGIN
    PRINT 'FK [FK_Rooms_Departments] already exists.';
END
GO

-- FK: Rooms.RoomTypeId -> RoomTypes.RoomTypeId
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Rooms_RoomTypes')
BEGIN
    ALTER TABLE [dbo].[Rooms]
    ADD CONSTRAINT [FK_Rooms_RoomTypes]
        FOREIGN KEY ([RoomTypeId]) REFERENCES [dbo].[RoomTypes]([RoomTypeId])
        ON DELETE NO ACTION ON UPDATE NO ACTION;
    PRINT 'Created FK [FK_Rooms_RoomTypes] (Rooms.RoomTypeId -> RoomTypes.RoomTypeId).';
END
ELSE
BEGIN
    PRINT 'FK [FK_Rooms_RoomTypes] already exists.';
END
GO

-- =============================================
-- Step 4: Create Indexes for Foreign Keys (recommended for performance)
-- =============================================

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_DepartmentId' AND object_id = OBJECT_ID(N'[dbo].[Rooms]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Rooms_DepartmentId] ON [dbo].[Rooms]([DepartmentId] ASC);
    PRINT 'Created index [IX_Rooms_DepartmentId].';
END
ELSE
BEGIN
    PRINT 'Index [IX_Rooms_DepartmentId] already exists.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Rooms_RoomTypeId' AND object_id = OBJECT_ID(N'[dbo].[Rooms]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Rooms_RoomTypeId] ON [dbo].[Rooms]([RoomTypeId] ASC);
    PRINT 'Created index [IX_Rooms_RoomTypeId].';
END
ELSE
BEGIN
    PRINT 'Index [IX_Rooms_RoomTypeId] already exists.';
END
GO

PRINT 'Update completed: [dbo].[Rooms] FK relationships to Departments and RoomTypes added.';
GO




