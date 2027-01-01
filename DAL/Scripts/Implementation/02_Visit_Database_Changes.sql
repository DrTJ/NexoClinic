-- =============================================
-- 02_Visit_Database_Changes.sql
-- =============================================
-- Purpose: Enhance visit system with visit types and link to appointments
-- Changes: Create VisitTypes table, alter Visits table
-- Note: All auditing will be done via C# code, no SQL triggers

USE [royapajo_ClinicData]
GO

-- =============================================
-- 1. CREATE VISITTYPES TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='VisitTypes' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[VisitTypes](
        [VisitTypeId] [int] IDENTITY(1,1) NOT NULL,
        [TypeName] [nvarchar](50) NOT NULL,
        [Description] [nvarchar](200) NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [DefaultDuration] [int] NULL, -- in minutes
        [RequiresAppointment] [bit] NOT NULL DEFAULT (1),
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [UpdatedAt] [datetime] NULL,
        CONSTRAINT [PK_VisitTypes] PRIMARY KEY CLUSTERED ([VisitTypeId] ASC),
        CONSTRAINT [UQ_VisitTypes_TypeName] UNIQUE NONCLUSTERED ([TypeName] ASC)
    );

    -- Insert default visit types
    INSERT INTO [dbo].[VisitTypes] ([TypeName], [Description], [IsActive], [DefaultDuration], [RequiresAppointment]) VALUES
    ('Initial', 'First visit for new patients', 1, 60, 1),
    ('Follow-up', 'Regular follow-up visit', 1, 45, 1),
    ('Emergency', 'Emergency or urgent visit', 1, 30, 0),
    ('Consultation', 'Consultation visit', 1, 30, 0),
    ('Check-up', 'Routine check-up visit', 1, 30, 1),
    ('Treatment', 'Specific treatment session', 1, 60, 1),
    ('Assessment', 'Assessment or evaluation visit', 1, 45, 1),
    ('Re-evaluation', 'Re-evaluation visit', 1, 30, 1);
END
GO

-- =============================================
-- 2. ALTER VISITS TABLE
-- =============================================
-- Add new columns to Visits table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'AppointmentId')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [AppointmentId] [bigint] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'VisitTypeId')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [VisitTypeId] [int] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'ActualStartTime')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [ActualStartTime] [datetime] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'ActualEndTime')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [ActualEndTime] [datetime] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'VisitDuration')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [VisitDuration] [int] NULL; -- in minutes
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'VisitStatus')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [VisitStatus] [nvarchar](20) NOT NULL DEFAULT ('Scheduled');
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'RoomId')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [RoomId] [bigint] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'CreatedBy')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [CreatedBy] [bigint] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'UpdatedBy')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [UpdatedBy] [bigint] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'UpdatedAt')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [UpdatedAt] [datetime] NULL;
END

-- =============================================
-- 3. CREATE FOREIGN KEY CONSTRAINTS
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_Appointments')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [FK_Visits_Appointments] FOREIGN KEY([AppointmentId])
    REFERENCES [dbo].[Appointments] ([AppointmentId]);
END

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_VisitTypes')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [FK_Visits_VisitTypes] FOREIGN KEY([VisitTypeId])
    REFERENCES [dbo].[VisitTypes] ([VisitTypeId]);
END

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_Rooms')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [FK_Visits_Rooms] FOREIGN KEY([RoomId])
    REFERENCES [dbo].[Rooms] ([RoomId]);
END

-- =============================================
-- 4. CREATE INDEXES FOR PERFORMANCE
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_AppointmentId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_AppointmentId] ON [dbo].[Visits]
    ([AppointmentId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_VisitTypeId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_VisitTypeId] ON [dbo].[Visits]
    ([VisitTypeId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_RoomId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_RoomId] ON [dbo].[Visits]
    ([RoomId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_VisitDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_VisitDate] ON [dbo].[Visits]
    ([VisitDateTime] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_PatientId_VisitDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_PatientId_VisitDate] ON [dbo].[Visits]
    ([PatientId] ASC, [VisitDateTime] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_MainPractitionerId_VisitDate')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_MainPractitionerId_VisitDate] ON [dbo].[Visits]
    ([MainPractitionerId] ASC, [VisitDateTime] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_VisitStatus')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_VisitStatus] ON [dbo].[Visits]
    ([VisitStatus] ASC);
END

-- =============================================
-- 5. SET DEFAULT VALUES FOR EXISTING RECORDS
-- =============================================
-- Set default VisitTypeId to 'Follow-up' (2) for existing visits
UPDATE [dbo].[Visits] SET [VisitTypeId] = 2 WHERE [VisitTypeId] IS NULL;

-- Set default VisitStatus to 'Completed' for existing visits (assuming they are historical)
UPDATE [dbo].[Visits] SET [VisitStatus] = 'Completed' WHERE [VisitStatus] = 'Scheduled';

-- Calculate VisitDuration for existing visits if ActualStartTime and ActualEndTime exist
UPDATE [dbo].[Visits]
SET [VisitDuration] = DATEDIFF(MINUTE, [ActualStartTime], [ActualEndTime])
WHERE [ActualStartTime] IS NOT NULL
  AND [ActualEndTime] IS NOT NULL
  AND [VisitDuration] IS NULL;

-- =============================================
-- 6. UPDATE VISITS TABLE CONSTRAINTS
-- =============================================
-- Make VisitTypeId NOT NULL after setting defaults
IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'VisitTypeId' AND is_nullable = 1)
BEGIN
    IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_VisitTypeId')
    BEGIN
        DROP INDEX [IX_Visits_VisitTypeId] ON [dbo].[Visits];
    END


    ALTER TABLE [dbo].[Visits] ALTER COLUMN [VisitTypeId] [int] NOT NULL;

    CREATE NONCLUSTERED INDEX [IX_Visits_VisitTypeId] ON [dbo].[Visits]
    ([VisitTypeId] ASC);
END

-- Add check constraint for VisitStatus values
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Visits_VisitStatus')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [CK_Visits_VisitStatus] CHECK ([VisitStatus] IN ('Scheduled', 'InProgress', 'Completed', 'Cancelled', 'NoShow'));
END

-- Add check constraint for VisitDuration
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Visits_VisitDuration')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [CK_Visits_VisitDuration] CHECK ([VisitDuration] >= 0 AND [VisitDuration] <= 480); -- 0 to 8 hours
END

-- =============================================
-- 7. UPDATE PATIENTVISITSERVICES TABLE (IF EXISTS)
-- =============================================
-- Ensure PatientVisitServices table has proper foreign keys
IF EXISTS (SELECT * FROM sysobjects WHERE name='PatientVisitServices' AND xtype='U')
BEGIN
    -- Add CreatedBy and UpdatedBy columns if they don't exist
    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PatientVisitServices') AND name = 'CreatedBy')
    BEGIN
        ALTER TABLE [dbo].[PatientVisitServices] ADD [CreatedBy] [bigint] NULL;
    END

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PatientVisitServices') AND name = 'UpdatedBy')
    BEGIN
        ALTER TABLE [dbo].[PatientVisitServices] ADD [UpdatedBy] [bigint] NULL;
    END

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PatientVisitServices') AND name = 'CreatedAt')
    BEGIN
        ALTER TABLE [dbo].[PatientVisitServices] ADD [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE());
    END

    IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PatientVisitServices') AND name = 'UpdatedAt')
    BEGIN
        ALTER TABLE [dbo].[PatientVisitServices] ADD [UpdatedAt] [datetime] NULL;
    END

    -- Add indexes for performance
    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientVisitServices_VisitId')
    BEGIN
        CREATE NONCLUSTERED INDEX [IX_PatientVisitServices_VisitId] ON [dbo].[PatientVisitServices]
        ([VisitId] ASC);
    END

    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientVisitServices_ServiceId')
    BEGIN
        CREATE NONCLUSTERED INDEX [IX_PatientVisitServices_ServiceId] ON [dbo].[PatientVisitServices]
        ([ServiceId] ASC);
    END

    IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientVisitServices_EmployeeId')
    BEGIN
        CREATE NONCLUSTERED INDEX [IX_PatientVisitServices_EmployeeId] ON [dbo].[PatientVisitServices]
        ([EmployeeId] ASC);
    END
END

PRINT 'Visit database changes completed successfully.'
GO
