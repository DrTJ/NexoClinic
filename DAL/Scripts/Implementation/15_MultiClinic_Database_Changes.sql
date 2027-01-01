-- =============================================
-- 15_MultiClinic_Database_Changes.sql
-- =============================================
-- Purpose: Add multi-clinic support by adding ClinicBranchId FK to key tables
-- Changes: Add ClinicBranchId columns to Appointments, Visits, Bills tables with proper FK constraints and indexes
-- Note: ClinicBranchId is nullable to maintain backward compatibility


-- =============================================
-- 1. ADD CLINICBRANCHID TO APPOINTMENTS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'ClinicBranchId')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [ClinicBranchId] [int] NULL;

    -- Add foreign key constraint
    ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [FK_Appointments_ClinicBranches]
        FOREIGN KEY ([ClinicBranchId]) REFERENCES [dbo].[ClinicBranches] ([ClinicBranchId]);

    -- Create index for performance
    CREATE NONCLUSTERED INDEX [IX_Appointments_ClinicBranchId]
        ON [dbo].[Appointments] ([ClinicBranchId] ASC);

    -- Update existing records to use default clinic branch (if exists)
    -- This assumes there's at least one clinic branch. Adjust as needed.
    DECLARE @DefaultClinicBranchId INT = (SELECT TOP 1 ClinicBranchId FROM [dbo].[ClinicBranches] WHERE IsDeleted = 0 ORDER BY ClinicBranchId);
    IF @DefaultClinicBranchId IS NOT NULL
    BEGIN
        UPDATE [dbo].[Appointments] SET ClinicBranchId = @DefaultClinicBranchId WHERE ClinicBranchId IS NULL;
    END
END
GO

-- =============================================
-- 2. ADD CLINICBRANCHID TO VISITS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'ClinicBranchId')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [ClinicBranchId] [int] NULL;

    -- Add foreign key constraint
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [FK_Visits_ClinicBranches]
        FOREIGN KEY ([ClinicBranchId]) REFERENCES [dbo].[ClinicBranches] ([ClinicBranchId]);

    -- Create index for performance
    CREATE NONCLUSTERED INDEX [IX_Visits_ClinicBranchId]
        ON [dbo].[Visits] ([ClinicBranchId] ASC);

    -- Update existing records to use default clinic branch (if exists)
    DECLARE @DefaultClinicBranchId INT = (SELECT TOP 1 ClinicBranchId FROM [dbo].[ClinicBranches] WHERE IsDeleted = 0 ORDER BY ClinicBranchId);
    IF @DefaultClinicBranchId IS NOT NULL
    BEGIN
        UPDATE [dbo].[Visits] SET ClinicBranchId = @DefaultClinicBranchId WHERE ClinicBranchId IS NULL;
    END
END
GO

-- =============================================
-- 3. ADD CLINICBRANCHID TO BILLS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'ClinicBranchId')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [ClinicBranchId] [int] NULL;

    -- Add foreign key constraint
    ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [FK_Bills_ClinicBranches]
        FOREIGN KEY ([ClinicBranchId]) REFERENCES [dbo].[ClinicBranches] ([ClinicBranchId]);

    -- Create index for performance
    CREATE NONCLUSTERED INDEX [IX_Bills_ClinicBranchId]
        ON [dbo].[Bills] ([ClinicBranchId] ASC);

    -- Update existing records to use default clinic branch (if exists)
    DECLARE @DefaultClinicBranchId INT = (SELECT TOP 1 ClinicBranchId FROM [dbo].[ClinicBranches] WHERE IsDeleted = 0 ORDER BY ClinicBranchId);
    IF @DefaultClinicBranchId IS NOT NULL
    BEGIN
        UPDATE [dbo].[Bills] SET ClinicBranchId = @DefaultClinicBranchId WHERE ClinicBranchId IS NULL;
    END
END
GO

-- =============================================
-- 4. CREATE COMPOSITE INDEXES FOR MULTI-CLINIC QUERIES
-- =============================================

-- Appointments: ClinicBranch + Date for scheduling queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'IX_Appointments_ClinicBranch_Date')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_ClinicBranch_Date]
        ON [dbo].[Appointments] ([ClinicBranchId] ASC, [StartTime] ASC)
        INCLUDE ([AppointmentId], [PatientId], [EmployeeId], [ServiceId], [AppointmentStatusId]);
END
GO

-- Visits: ClinicBranch + Date for visit history queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'IX_Visits_ClinicBranch_Date')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_ClinicBranch_Date]
        ON [dbo].[Visits] ([ClinicBranchId] ASC, [VisitDateTime] ASC)
        INCLUDE ([VisitId], [PatientId], [MainPractitionerId], [VisitTypeId]);
END
GO

-- Bills: ClinicBranch + Status + Date for billing queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'IX_Bills_ClinicBranch_Status_Date')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_ClinicBranch_Status_Date]
        ON [dbo].[Bills] ([ClinicBranchId] ASC, [BillStatusId] ASC, [CreatedAt] ASC)
        INCLUDE ([Id], [PatientId], [TotalCost], [PatientPayAmount]);
END
GO

-- =============================================
-- 5. UPDATE EXISTING VIEWS TO INCLUDE CLINIC BRANCH (IF NEEDED)
-- =============================================

-- Note: Update any existing views that might need ClinicBranchId filtering
-- This is handled in the application layer by adding ClinicBranchId to queries

-- =============================================
-- VERIFICATION QUERIES
-- =============================================

-- Check that all columns were added successfully
SELECT
    'Appointments' AS TableName,
    COUNT(*) AS ClinicBranchIdColumnExists
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'ClinicBranchId'

UNION ALL

SELECT
    'Visits' AS TableName,
    COUNT(*) AS ClinicBranchIdColumnExists
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'ClinicBranchId'

UNION ALL

SELECT
    'Bills' AS TableName,
    COUNT(*) AS ClinicBranchIdColumnExists
FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'ClinicBranchId';
GO

PRINT 'Multi-clinic database changes completed successfully!'
PRINT 'Remember to update your Entity Framework models and context to include the new ClinicBranchId properties.'
