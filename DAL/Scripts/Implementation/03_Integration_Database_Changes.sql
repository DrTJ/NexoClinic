-- =============================================
-- 03_Integration_Database_Changes.sql
-- =============================================
-- Purpose: Link Bills to Appointments and Visits for workflow integration
-- Changes: Add VisitId and AppointmentId FKs to Bills table
-- Note: All auditing will be done via C# code, no SQL triggers

USE [royapajo_ClinicData]
GO

-- =============================================
-- 1. ALTER BILLS TABLE - ADD WORKFLOW LINKS
-- =============================================
-- Add VisitId FK to Bills table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'VisitId')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [VisitId] [bigint] NULL;
END

-- Add AppointmentId FK to Bills table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'AppointmentId')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [AppointmentId] [bigint] NULL;
END

-- Add WorkflowSource to track where the bill originated
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'WorkflowSource')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [WorkflowSource] [nvarchar](20) NULL; -- 'Appointment', 'Visit', 'Manual'
END

-- Add GeneratedBy to track who/what generated the bill
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'GeneratedBy')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [GeneratedBy] [bigint] NULL; -- UserId or NULL for automatic generation
END

-- Add GeneratedAt timestamp
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Bills') AND name = 'GeneratedAt')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD [GeneratedAt] [datetime] NULL;
END

-- =============================================
-- 2. CREATE FOREIGN KEY CONSTRAINTS
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Bills_Visits')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [FK_Bills_Visits] FOREIGN KEY([VisitId])
    REFERENCES [dbo].[Visits] ([VisitId]);
END

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Bills_Appointments_Workflow')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [FK_Bills_Appointments_Workflow] FOREIGN KEY([AppointmentId])
    REFERENCES [dbo].[Appointments] ([AppointmentId]);
END

-- =============================================
-- 3. CREATE INDEXES FOR PERFORMANCE
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_VisitId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_VisitId] ON [dbo].[Bills]
    ([VisitId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_AppointmentId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_AppointmentId] ON [dbo].[Bills]
    ([AppointmentId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_WorkflowSource')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_WorkflowSource] ON [dbo].[Bills]
    ([WorkflowSource] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_GeneratedAt')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_GeneratedAt] ON [dbo].[Bills]
    ([GeneratedAt] ASC);
END

-- Composite index for workflow queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Bills_Workflow_Patient')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Bills_Workflow_Patient] ON [dbo].[Bills]
    ([PatientId] ASC, [VisitId] ASC, [AppointmentId] ASC, [WorkflowSource] ASC);
END

-- =============================================
-- 4. ADD CHECK CONSTRAINTS
-- =============================================
-- IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Bills_WorkflowSource')
-- BEGIN
--     ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [CK_Bills_WorkflowSource] CHECK ([WorkflowSource] IN ('Appointment', 'Visit', 'Manual'));
-- END

-- Constraint to ensure only one of VisitId or AppointmentId is set (unless manual)
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE name = 'CK_Bills_Workflow_Consistency')
BEGIN
    ALTER TABLE [dbo].[Bills] ADD CONSTRAINT [CK_Bills_Workflow_Consistency]
    CHECK (
        ([WorkflowSource] = 'Manual' AND [VisitId] IS NULL AND [AppointmentId] IS NULL) OR
        ([WorkflowSource] = 'Visit' AND [VisitId] IS NOT NULL AND [AppointmentId] IS NULL) OR
        ([WorkflowSource] = 'Appointment' AND [AppointmentId] IS NOT NULL AND [VisitId] IS NULL) OR
        ([WorkflowSource] IS NULL) -- Allow NULL for backward compatibility
    );
END

-- =============================================
-- 5. SET DEFAULT VALUES FOR EXISTING RECORDS
-- =============================================
-- Set WorkflowSource to 'Manual' for existing bills
UPDATE [dbo].[Bills] SET [WorkflowSource] = 'Manual' WHERE [WorkflowSource] IS NULL;

-- Set GeneratedAt to CreatedAt for existing bills
UPDATE [dbo].[Bills] SET [GeneratedAt] = [CreatedAt] WHERE [GeneratedAt] IS NULL;

-- =============================================
-- 6. ALTER VISITS TABLE - ADD BILLING LINKS
-- =============================================
-- Add BillId FK to Visits table (nullable - visits may not have bills yet)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Visits') AND name = 'BillId')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD [BillId] [bigint] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Visits_Bills')
BEGIN
    ALTER TABLE [dbo].[Visits] ADD CONSTRAINT [FK_Visits_Bills] FOREIGN KEY([BillId])
    REFERENCES [dbo].[Bills] ([Id]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Visits_BillId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Visits_BillId] ON [dbo].[Visits]
    ([BillId] ASC);
END

-- =============================================
-- 7. ALTER APPOINTMENTS TABLE - ADD BILLING LINKS
-- =============================================
-- Add BillId FK to Appointments table (nullable - appointments may not have bills yet)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'BillId')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [BillId] [bigint] NULL;
END

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_Bills')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [FK_Appointments_Bills] FOREIGN KEY([BillId])
    REFERENCES [dbo].[Bills] ([Id]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_BillId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_BillId] ON [dbo].[Appointments]
    ([BillId] ASC);
END

-- =============================================
-- 8. CREATE WORKFLOW STATUS TRACKING
-- =============================================
-- Create a view to track workflow progress
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_WorkflowStatus')
BEGIN
    DROP VIEW [dbo].[vw_WorkflowStatus];
END
GO

CREATE VIEW [dbo].[vw_WorkflowStatus] AS
SELECT
    a.AppointmentId,
    a.PatientId,
    a.ServiceId,
    a.EmployeeId,
    a.StartTime,
    a.EndTime,
    a.AppointmentStatusId,
    a.CheckInTime,
    a.CheckOutTime,

    v.VisitId,
    v.VisitDateTime,
    v.Description as VisitDescription,
    v.VisitStatus,
    v.ActualStartTime,
    v.ActualEndTime,
    v.VisitDuration,

    b.Id as BillId,
    b.BillNumber,
    b.TotalCost,
    b.IsPaid,
    b.BillStatusId,
    b.WorkflowSource,
    b.GeneratedAt,

    -- Workflow status calculation
    CASE
        WHEN a.AppointmentId IS NOT NULL AND a.AppointmentStatusId = 2 AND v.VisitId IS NULL THEN 'Ready for Visit'
        WHEN v.VisitId IS NOT NULL AND v.VisitStatus = 'Completed' AND b.Id IS NULL THEN 'Ready for Billing'
        WHEN b.Id IS NOT NULL AND b.IsPaid = 0 THEN 'Bill Pending Payment'
        WHEN b.Id IS NOT NULL AND b.IsPaid = 1 THEN 'Completed'
        ELSE 'In Progress'
    END as WorkflowStatus,

    -- Days since appointment
    DATEDIFF(DAY, a.StartTime, GETUTCDATE()) as DaysSinceAppointment

FROM Appointments a
LEFT JOIN Visits v ON a.AppointmentId = v.AppointmentId
LEFT JOIN Bills b ON (b.AppointmentId = a.AppointmentId OR b.VisitId = v.VisitId)
WHERE a.StartTime >= DATEADD(DAY, -90, GETUTCDATE()) -- Last 90 days
GO

-- =============================================
-- 9. CREATE WORKFLOW VALIDATION FUNCTIONS
-- =============================================
-- Function to check if appointment can be converted to visit
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'fn_CanConvertAppointmentToVisit' AND type = 'FN')
BEGIN
    DROP FUNCTION [dbo].[fn_CanConvertAppointmentToVisit];
END
GO

CREATE FUNCTION [dbo].[fn_CanConvertAppointmentToVisit] (@AppointmentId bigint)
RETURNS bit
AS
BEGIN
    DECLARE @CanConvert bit = 0;
    DECLARE @Status int;
    DECLARE @VisitExists int;

    SELECT @Status = AppointmentStatusId FROM Appointments WHERE AppointmentId = @AppointmentId;
    SELECT @VisitExists = COUNT(*) FROM Visits WHERE AppointmentId = @AppointmentId;

    IF @Status = 2 AND @VisitExists = 0 -- Completed and no visit exists
        SET @CanConvert = 1;

    RETURN @CanConvert;
END
GO

-- Function to check if visit can be billed
IF EXISTS (SELECT * FROM sys.objects WHERE name = 'fn_CanBillVisit' AND type = 'FN')
BEGIN
    DROP FUNCTION [dbo].[fn_CanBillVisit];
END
GO

CREATE FUNCTION [dbo].[fn_CanBillVisit] (@VisitId bigint)
RETURNS bit
AS
BEGIN
    DECLARE @CanBill bit = 0;
    DECLARE @Status nvarchar(20);
    DECLARE @BillExists int;

    SELECT @Status = VisitStatus FROM Visits WHERE VisitId = @VisitId;
    SELECT @BillExists = COUNT(*) FROM Bills WHERE VisitId = @VisitId;

    IF @Status = 'Completed' AND @BillExists = 0 -- Completed and no bill exists
        SET @CanBill = 1;

    RETURN @CanBill;
END
GO

PRINT 'Integration database changes completed successfully.'
GO
