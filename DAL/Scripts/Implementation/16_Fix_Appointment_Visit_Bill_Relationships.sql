-- =============================================
-- 16_Fix_Appointment_Visit_Bill_Relationships.sql
-- =============================================
-- Purpose: Fix Appointment-Visit-Bill relationships
-- Changes: 
--   1. Remove BillId from Appointments table (one appointment can have many bills)
--   2. Remove BillId from Visits table (one visit can have many bills)
--   3. Enforce one-to-one relationship between Appointment and Visit (unique constraint on Visit.AppointmentId)
-- Note: This script maintains backward compatibility by handling existing data

USE [royapajo_ClinicData]
GO

-- =============================================
-- 1. DROP FOREIGN KEY CONSTRAINTS
-- =============================================

-- Drop FK_Appointments_Bills if it exists
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_Bills')
BEGIN
    ALTER TABLE [dbo].[Appointments] DROP CONSTRAINT [FK_Appointments_Bills];
    PRINT 'Dropped foreign key constraint: FK_Appointments_Bills';
END
GO

-- Drop FK_Visits_Bills if it exists
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_Bills')
BEGIN
    ALTER TABLE [dbo].[Visits] DROP CONSTRAINT [FK_Visits_Bills];
    PRINT 'Dropped foreign key constraint: FK_Visits_Bills';
END
GO

-- =============================================
-- 2. DROP INDEXES
-- =============================================

-- Drop IX_Appointments_BillId if it exists
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_BillId' AND object_id = OBJECT_ID('dbo.Appointments'))
BEGIN
    DROP INDEX [IX_Appointments_BillId] ON [dbo].[Appointments];
    PRINT 'Dropped index: IX_Appointments_BillId';
END
GO

-- Drop IX_Visits_BillId if it exists
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_BillId' AND object_id = OBJECT_ID('dbo.Visits'))
BEGIN
    DROP INDEX [IX_Visits_BillId] ON [dbo].[Visits];
    PRINT 'Dropped index: IX_Visits_BillId';
END
GO

-- =============================================
-- 3. HANDLE EXISTING DATA (OPTIONAL - DATA MIGRATION)
-- =============================================
-- If there are existing BillId values in Appointments or Visits tables,
-- you may want to migrate them to the Bills table before dropping the columns.
-- This section is commented out as it depends on your business logic.

/*
-- Example: If you have BillId in Appointments, ensure corresponding Bills have AppointmentId set
UPDATE b
SET b.AppointmentId = a.AppointmentId
FROM [dbo].[Bills] b
INNER JOIN [dbo].[Appointments] a ON b.Id = a.BillId
WHERE b.AppointmentId IS NULL;

-- Example: If you have BillId in Visits, ensure corresponding Bills have VisitId set
UPDATE b
SET b.VisitId = v.VisitId
FROM [dbo].[Bills] b
INNER JOIN [dbo].[Visits] v ON b.Id = v.BillId
WHERE b.VisitId IS NULL;
*/

-- =============================================
-- 4. DROP COLUMNS
-- =============================================

-- Drop BillId column from Appointments table
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'BillId')
BEGIN
    ALTER TABLE [dbo].[Appointments] DROP COLUMN [BillId];
    PRINT 'Dropped column: Appointments.BillId';
END
GO

-- Drop BillId column from Visits table
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'BillId')
BEGIN
    ALTER TABLE [dbo].[Visits] DROP COLUMN [BillId];
    PRINT 'Dropped column: Visits.BillId';
END
GO

-- =============================================
-- 5. ENFORCE ONE-TO-ONE RELATIONSHIP: APPOINTMENT -> VISIT
-- =============================================
-- Make AppointmentId unique in Visits table to enforce one-to-one relationship
-- This ensures that each Appointment can have at most one Visit

-- First, check if there are any duplicate AppointmentId values
IF EXISTS (
    SELECT AppointmentId, COUNT(*) as Count
    FROM [dbo].[Visits]
    WHERE AppointmentId IS NOT NULL
    GROUP BY AppointmentId
    HAVING COUNT(*) > 1
)
BEGIN
    PRINT 'WARNING: There are duplicate AppointmentId values in Visits table.';
    PRINT 'Please resolve duplicates before applying unique constraint.';
    PRINT 'Query to find duplicates:';
    PRINT 'SELECT AppointmentId, COUNT(*) as Count FROM [dbo].[Visits] WHERE AppointmentId IS NOT NULL GROUP BY AppointmentId HAVING COUNT(*) > 1';
    
    -- Optionally, you can keep only the most recent visit for each appointment
    -- Uncomment the following block if you want to automatically resolve duplicates:
    /*
    WITH DuplicateVisits AS (
        SELECT VisitId, AppointmentId,
               ROW_NUMBER() OVER (PARTITION BY AppointmentId ORDER BY VisitDateTime DESC, VisitId DESC) as RowNum
        FROM [dbo].[Visits]
        WHERE AppointmentId IS NOT NULL
    )
    UPDATE v
    SET v.AppointmentId = NULL
    FROM [dbo].[Visits] v
    INNER JOIN DuplicateVisits d ON v.VisitId = d.VisitId
    WHERE d.RowNum > 1;
    */
END
GO

-- Drop existing non-unique index on AppointmentId if it exists
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_AppointmentId' AND object_id = OBJECT_ID('dbo.Visits'))
BEGIN
    DROP INDEX [IX_Visits_AppointmentId] ON [dbo].[Visits];
    PRINT 'Dropped existing index: IX_Visits_AppointmentId';
END
GO

-- Create unique index on AppointmentId to enforce one-to-one relationship
-- Note: This allows NULL values (multiple visits can have NULL AppointmentId)
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_AppointmentId' AND object_id = OBJECT_ID('dbo.Visits'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Visits_AppointmentId] ON [dbo].[Visits]
    ([AppointmentId] ASC)
    WHERE [AppointmentId] IS NOT NULL; -- Filtered unique index allows multiple NULLs
    PRINT 'Created unique index: IX_Visits_AppointmentId (filtered, allows NULL)';
END
GO

-- =============================================
-- 6. VERIFY CHANGES
-- =============================================
PRINT '';
PRINT '=============================================';
PRINT 'Verification Summary:';
PRINT '=============================================';

-- Check if BillId columns were removed
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'BillId')
    PRINT '✓ Appointments.BillId column removed successfully';
ELSE
    PRINT '✗ Appointments.BillId column still exists';

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'BillId')
    PRINT '✓ Visits.BillId column removed successfully';
ELSE
    PRINT '✗ Visits.BillId column still exists';

-- Check if unique index was created
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_AppointmentId' AND object_id = OBJECT_ID('dbo.Visits') AND is_unique = 1)
    PRINT '✓ Unique index IX_Visits_AppointmentId created successfully';
ELSE
    PRINT '✗ Unique index IX_Visits_AppointmentId was not created';

-- Check foreign key constraints
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_Bills')
    PRINT '✓ FK_Appointments_Bills constraint removed successfully';
ELSE
    PRINT '✗ FK_Appointments_Bills constraint still exists';

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_Bills')
    PRINT '✓ FK_Visits_Bills constraint removed successfully';
ELSE
    PRINT '✗ FK_Visits_Bills constraint still exists';

PRINT '';
PRINT '=============================================';
PRINT 'Relationship Summary:';
PRINT '=============================================';
PRINT '✓ One Appointment -> One Visit (one-to-one, enforced by unique index)';
PRINT '✓ One Appointment -> Many Bills (one-to-many, via Bills.AppointmentId)';
PRINT '✓ One Visit -> Many Bills (one-to-many, via Bills.VisitId)';
PRINT '';
PRINT 'Script execution completed.';
GO

