-- =============================================
-- Physical Therapy Clinic Appointment System
-- Created: October 26, 2025
-- Description: This script creates tables for managing physical therapy appointments
--              with hourly availability slots and patient assignment capabilities
-- =============================================

USE [master]
GO

-- =============================================
-- 1. PHYSICAL THERAPY AVAILABILITY SLOTS TABLE
-- Purpose: Define available time slots with capacity for each hour/day/service
-- =============================================
IF OBJECT_ID(N'[dbo].[PhysicalTherapyAvailabilitySlots]', N'U') IS NOT NULL
    DROP TABLE [dbo].[PhysicalTherapyAvailabilitySlots]
GO

CREATE TABLE [dbo].[PhysicalTherapyAvailabilitySlots](
    [SlotId] [bigint] IDENTITY(1,1) NOT NULL,
    [ServiceId] [bigint] NOT NULL,
    [EmployeeId] [bigint] NULL, -- Optional: Assign specific therapist to slot
    [SlotDate] [date] NOT NULL,
    [SlotStartTime] [time](7) NOT NULL,
    [SlotEndTime] [time](7) NOT NULL,
    [TotalCapacity] [int] NOT NULL, -- Total number of patients that can be scheduled
    [AvailableCapacity] [int] NOT NULL, -- Remaining available slots
    [IsActive] [bit] NOT NULL DEFAULT 1,
    [Notes] [nvarchar](500) NULL,
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [CreatedBy] [bigint] NOT NULL,
    [UpdatedAt] [datetime] NULL,
    [UpdatedBy] [bigint] NULL,
    CONSTRAINT [PK_PhysicalTherapyAvailabilitySlots] PRIMARY KEY CLUSTERED ([SlotId] ASC),
    CONSTRAINT [FK_PTAvailabilitySlots_Services] FOREIGN KEY([ServiceId]) 
        REFERENCES [dbo].[Services]([ServiceId]),
    CONSTRAINT [FK_PTAvailabilitySlots_Employees] FOREIGN KEY([EmployeeId]) 
        REFERENCES [dbo].[Employees]([EmployeeId]),
    CONSTRAINT [CK_PTAvailabilitySlots_Capacity] CHECK ([TotalCapacity] > 0),
    CONSTRAINT [CK_PTAvailabilitySlots_AvailableCapacity] CHECK ([AvailableCapacity] >= 0 AND [AvailableCapacity] <= [TotalCapacity]),
    CONSTRAINT [CK_PTAvailabilitySlots_TimeRange] CHECK ([SlotEndTime] > [SlotStartTime])
) ON [PRIMARY]
GO

-- Create indexes for better query performance
CREATE NONCLUSTERED INDEX [IX_PTAvailabilitySlots_Date_Service] 
    ON [dbo].[PhysicalTherapyAvailabilitySlots]([SlotDate], [ServiceId])
    INCLUDE ([SlotStartTime], [SlotEndTime], [AvailableCapacity])
GO

CREATE NONCLUSTERED INDEX [IX_PTAvailabilitySlots_Employee_Date] 
    ON [dbo].[PhysicalTherapyAvailabilitySlots]([EmployeeId], [SlotDate])
    WHERE [IsActive] = 1
GO

CREATE NONCLUSTERED INDEX [IX_PTAvailabilitySlots_IsActive] 
    ON [dbo].[PhysicalTherapyAvailabilitySlots]([IsActive])
    INCLUDE ([SlotDate], [ServiceId], [AvailableCapacity])
GO

-- =============================================
-- 2. PHYSICAL THERAPY APPOINTMENTS TABLE
-- Purpose: Store patient appointments assigned to availability slots
-- =============================================
IF OBJECT_ID(N'[dbo].[PhysicalTherapyAppointments]', N'U') IS NOT NULL
    DROP TABLE [dbo].[PhysicalTherapyAppointments]
GO

CREATE TABLE [dbo].[PhysicalTherapyAppointments](
    [AppointmentId] [bigint] IDENTITY(1,1) NOT NULL,
    [SlotId] [bigint] NOT NULL,
    [PatientId] [bigint] NOT NULL,
    [ServiceId] [bigint] NOT NULL,
    [EmployeeId] [bigint] NOT NULL, -- The therapist assigned to this appointment
    [AppointmentDate] [date] NOT NULL,
    [AppointmentStartTime] [time](7) NOT NULL,
    [AppointmentEndTime] [time](7) NOT NULL,
    [Status] [nvarchar](20) NOT NULL DEFAULT 'Scheduled', 
    -- Status values: 'Scheduled', 'Confirmed', 'InProgress', 'Completed', 'Cancelled', 'NoShow', 'Rescheduled'
    [IsFirstVisit] [bit] NOT NULL DEFAULT 0,
    [ChiefComplaint] [nvarchar](500) NULL, -- Main reason for visit
    [TreatmentNotes] [nvarchar](max) NULL,
    [PatientNotes] [nvarchar](500) NULL, -- Notes from patient
    [ClinicalNotes] [nvarchar](max) NULL, -- Notes from therapist
    [NextAppointmentRecommendation] [nvarchar](500) NULL,
    [CancellationReason] [nvarchar](500) NULL,
    [ReminderSent] [bit] NOT NULL DEFAULT 0,
    [ReminderSentAt] [datetime] NULL,
    [CheckInTime] [datetime] NULL, -- When patient checked in
    [CheckOutTime] [datetime] NULL, -- When patient checked out
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [CreatedBy] [bigint] NOT NULL,
    [UpdatedAt] [datetime] NULL,
    [UpdatedBy] [bigint] NULL,
    CONSTRAINT [PK_PhysicalTherapyAppointments] PRIMARY KEY CLUSTERED ([AppointmentId] ASC),
    CONSTRAINT [FK_PTAppointments_AvailabilitySlots] FOREIGN KEY([SlotId]) 
        REFERENCES [dbo].[PhysicalTherapyAvailabilitySlots]([SlotId]),
    CONSTRAINT [FK_PTAppointments_Patients] FOREIGN KEY([PatientId]) 
        REFERENCES [dbo].[Patients]([PatientId]),
    CONSTRAINT [FK_PTAppointments_Services] FOREIGN KEY([ServiceId]) 
        REFERENCES [dbo].[Services]([ServiceId]),
    CONSTRAINT [FK_PTAppointments_Employees] FOREIGN KEY([EmployeeId]) 
        REFERENCES [dbo].[Employees]([EmployeeId]),
    CONSTRAINT [CK_PTAppointments_Status] CHECK ([Status] IN 
        ('Scheduled', 'Confirmed', 'InProgress', 'Completed', 'Cancelled', 'NoShow', 'Rescheduled')),
    CONSTRAINT [CK_PTAppointments_TimeRange] CHECK ([AppointmentEndTime] > [AppointmentStartTime])
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

-- Create indexes for better query performance
CREATE NONCLUSTERED INDEX [IX_PTAppointments_Patient_Date] 
    ON [dbo].[PhysicalTherapyAppointments]([PatientId], [AppointmentDate])
    INCLUDE ([Status], [ServiceId])
GO

CREATE NONCLUSTERED INDEX [IX_PTAppointments_Employee_Date] 
    ON [dbo].[PhysicalTherapyAppointments]([EmployeeId], [AppointmentDate])
    INCLUDE ([Status], [PatientId])
GO

CREATE NONCLUSTERED INDEX [IX_PTAppointments_Slot] 
    ON [dbo].[PhysicalTherapyAppointments]([SlotId])
    INCLUDE ([Status])
GO

CREATE NONCLUSTERED INDEX [IX_PTAppointments_Status_Date] 
    ON [dbo].[PhysicalTherapyAppointments]([Status], [AppointmentDate])
    INCLUDE ([PatientId], [EmployeeId])
GO

CREATE NONCLUSTERED INDEX [IX_PTAppointments_Date_Service] 
    ON [dbo].[PhysicalTherapyAppointments]([AppointmentDate], [ServiceId])
    WHERE [Status] NOT IN ('Cancelled', 'NoShow')
GO

-- =============================================
-- 3. APPOINTMENT HISTORY TABLE
-- Purpose: Track all changes to appointments for audit purposes
-- =============================================
IF OBJECT_ID(N'[dbo].[PhysicalTherapyAppointmentHistory]', N'U') IS NOT NULL
    DROP TABLE [dbo].[PhysicalTherapyAppointmentHistory]
GO

CREATE TABLE [dbo].[PhysicalTherapyAppointmentHistory](
    [HistoryId] [bigint] IDENTITY(1,1) NOT NULL,
    [AppointmentId] [bigint] NOT NULL,
    [Action] [nvarchar](50) NOT NULL, -- 'Created', 'Updated', 'Cancelled', 'Rescheduled', 'Completed'
    [OldStatus] [nvarchar](20) NULL,
    [NewStatus] [nvarchar](20) NULL,
    [OldSlotId] [bigint] NULL,
    [NewSlotId] [bigint] NULL,
    [OldDate] [date] NULL,
    [NewDate] [date] NULL,
    [OldTime] [time](7) NULL,
    [NewTime] [time](7) NULL,
    [ChangeReason] [nvarchar](500) NULL,
    [ChangedBy] [bigint] NOT NULL,
    [ChangedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_PTAppointmentHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC),
    CONSTRAINT [FK_PTAppointmentHistory_Appointments] FOREIGN KEY([AppointmentId]) 
        REFERENCES [dbo].[PhysicalTherapyAppointments]([AppointmentId])
) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_PTAppointmentHistory_AppointmentId] 
    ON [dbo].[PhysicalTherapyAppointmentHistory]([AppointmentId])
    INCLUDE ([ChangedAt], [Action])
GO

-- =============================================
-- 4. RECURRING AVAILABILITY TEMPLATES TABLE
-- Purpose: Define recurring availability patterns (e.g., every Monday 9-10 AM)
-- =============================================
IF OBJECT_ID(N'[dbo].[PhysicalTherapyRecurringAvailability]', N'U') IS NOT NULL
    DROP TABLE [dbo].[PhysicalTherapyRecurringAvailability]
GO

CREATE TABLE [dbo].[PhysicalTherapyRecurringAvailability](
    [TemplateId] [bigint] IDENTITY(1,1) NOT NULL,
    [ServiceId] [bigint] NOT NULL,
    [EmployeeId] [bigint] NULL,
    [DayOfWeek] [int] NOT NULL, -- 1=Monday, 2=Tuesday, ..., 7=Sunday
    [StartTime] [time](7) NOT NULL,
    [EndTime] [time](7) NOT NULL,
    [TotalCapacity] [int] NOT NULL,
    [IsActive] [bit] NOT NULL DEFAULT 1,
    [EffectiveFromDate] [date] NOT NULL,
    [EffectiveToDate] [date] NULL,
    [Notes] [nvarchar](500) NULL,
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [CreatedBy] [bigint] NOT NULL,
    [UpdatedAt] [datetime] NULL,
    [UpdatedBy] [bigint] NULL,
    CONSTRAINT [PK_PTRecurringAvailability] PRIMARY KEY CLUSTERED ([TemplateId] ASC),
    CONSTRAINT [FK_PTRecurringAvailability_Services] FOREIGN KEY([ServiceId]) 
        REFERENCES [dbo].[Services]([ServiceId]),
    CONSTRAINT [FK_PTRecurringAvailability_Employees] FOREIGN KEY([EmployeeId]) 
        REFERENCES [dbo].[Employees]([EmployeeId]),
    CONSTRAINT [CK_PTRecurringAvailability_DayOfWeek] CHECK ([DayOfWeek] BETWEEN 1 AND 7),
    CONSTRAINT [CK_PTRecurringAvailability_Capacity] CHECK ([TotalCapacity] > 0),
    CONSTRAINT [CK_PTRecurringAvailability_TimeRange] CHECK ([EndTime] > [StartTime])
) ON [PRIMARY]
GO

CREATE NONCLUSTERED INDEX [IX_PTRecurringAvailability_Service_Day] 
    ON [dbo].[PhysicalTherapyRecurringAvailability]([ServiceId], [DayOfWeek])
    WHERE [IsActive] = 1
GO

-- =============================================
-- 5. USEFUL VIEWS
-- =============================================

-- View: Available Slots Summary
GO
CREATE VIEW [dbo].[vw_PTAvailableSlotsSummary]
AS
SELECT 
    s.SlotId,
    s.SlotDate,
    s.SlotStartTime,
    s.SlotEndTime,
    s.TotalCapacity,
    s.AvailableCapacity,
    srv.Name AS ServiceName,
    srv.Duration AS ServiceDuration,
    srv.Price AS ServicePrice,
    CASE 
        WHEN s.EmployeeId IS NOT NULL 
        THEN e.FirstName + ' ' + e.LastName 
        ELSE 'Any Therapist' 
    END AS TherapistName,
    e.Specialization AS TherapistSpecialization,
    CASE 
        WHEN s.AvailableCapacity = 0 THEN 'Full'
        WHEN s.AvailableCapacity = s.TotalCapacity THEN 'Open'
        ELSE 'Partial'
    END AS SlotStatus
FROM [dbo].[PhysicalTherapyAvailabilitySlots] s
INNER JOIN [dbo].[Services] srv ON s.ServiceId = srv.ServiceId
LEFT JOIN [dbo].[Employees] e ON s.EmployeeId = e.EmployeeId
WHERE s.IsActive = 1 
    AND s.SlotDate >= CAST(GETDATE() AS DATE)
GO

-- View: Patient Appointments Overview
GO
CREATE VIEW [dbo].[vw_PTPatientAppointmentsOverview]
AS
SELECT 
    a.AppointmentId,
    p.PatientId,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.Phone AS PatientPhone,
    p.Email AS PatientEmail,
    a.AppointmentDate,
    a.AppointmentStartTime,
    a.AppointmentEndTime,
    srv.Name AS ServiceName,
    e.FirstName + ' ' + e.LastName AS TherapistName,
    e.Specialization AS TherapistSpecialization,
    a.Status,
    a.IsFirstVisit,
    a.ChiefComplaint,
    a.ReminderSent,
    CASE 
        WHEN a.Status = 'Scheduled' AND a.AppointmentDate = CAST(GETDATE() AS DATE) THEN 'Today'
        WHEN a.Status = 'Scheduled' AND a.AppointmentDate > CAST(GETDATE() AS DATE) THEN 'Upcoming'
        WHEN a.Status = 'Scheduled' AND a.AppointmentDate < CAST(GETDATE() AS DATE) THEN 'Past Due'
        ELSE a.Status
    END AS AppointmentStatus
FROM [dbo].[PhysicalTherapyAppointments] a
INNER JOIN [dbo].[Patients] p ON a.PatientId = p.PatientId
INNER JOIN [dbo].[Services] srv ON a.ServiceId = srv.ServiceId
INNER JOIN [dbo].[Employees] e ON a.EmployeeId = e.EmployeeId
WHERE p.IsDeleted = 0
GO

-- View: Therapist Daily Schedule
GO
CREATE VIEW [dbo].[vw_PTTherapistDailySchedule]
AS
SELECT 
    e.EmployeeId,
    e.FirstName + ' ' + e.LastName AS TherapistName,
    e.Specialization,
    a.AppointmentDate,
    a.AppointmentStartTime,
    a.AppointmentEndTime,
    p.FirstName + ' ' + p.LastName AS PatientName,
    p.Phone AS PatientPhone,
    srv.Name AS ServiceName,
    a.Status,
    a.ChiefComplaint,
    a.CheckInTime,
    CASE 
        WHEN a.CheckInTime IS NOT NULL AND a.CheckOutTime IS NULL THEN 'In Session'
        WHEN a.CheckOutTime IS NOT NULL THEN 'Completed'
        WHEN a.Status = 'Scheduled' AND CAST(GETDATE() AS TIME) > a.AppointmentStartTime 
            AND a.AppointmentDate = CAST(GETDATE() AS DATE) THEN 'Late/No Show'
        ELSE 'Scheduled'
    END AS CurrentStatus
FROM [dbo].[Employees] e
INNER JOIN [dbo].[PhysicalTherapyAppointments] a ON e.EmployeeId = a.EmployeeId
INNER JOIN [dbo].[Patients] p ON a.PatientId = p.PatientId
INNER JOIN [dbo].[Services] srv ON a.ServiceId = srv.ServiceId
WHERE e.IsDeleted = 0 
    AND a.Status NOT IN ('Cancelled')
GO

-- =============================================
-- 6. STORED PROCEDURES
-- =============================================

-- SP: Create Availability Slots from Template
GO
CREATE PROCEDURE [dbo].[sp_PTGenerateSlotsFromTemplate]
    @TemplateId BIGINT,
    @StartDate DATE,
    @EndDate DATE,
    @CreatedBy BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @ServiceId BIGINT, @EmployeeId BIGINT, @DayOfWeek INT, 
            @StartTime TIME, @EndTime TIME, @Capacity INT;
    
    -- Get template details
    SELECT 
        @ServiceId = ServiceId,
        @EmployeeId = EmployeeId,
        @DayOfWeek = DayOfWeek,
        @StartTime = StartTime,
        @EndTime = EndTime,
        @Capacity = TotalCapacity
    FROM [dbo].[PhysicalTherapyRecurringAvailability]
    WHERE TemplateId = @TemplateId AND IsActive = 1;
    
    -- Generate slots for each matching day
    DECLARE @CurrentDate DATE = @StartDate;
    
    WHILE @CurrentDate <= @EndDate
    BEGIN
        IF DATEPART(WEEKDAY, @CurrentDate) = @DayOfWeek
        BEGIN
            -- Check if slot doesn't already exist
            IF NOT EXISTS (
                SELECT 1 
                FROM [dbo].[PhysicalTherapyAvailabilitySlots]
                WHERE SlotDate = @CurrentDate 
                    AND ServiceId = @ServiceId
                    AND SlotStartTime = @StartTime
                    AND SlotEndTime = @EndTime
                    AND (EmployeeId = @EmployeeId OR (@EmployeeId IS NULL AND EmployeeId IS NULL))
            )
            BEGIN
                INSERT INTO [dbo].[PhysicalTherapyAvailabilitySlots]
                    (ServiceId, EmployeeId, SlotDate, SlotStartTime, SlotEndTime, 
                     TotalCapacity, AvailableCapacity, IsActive, CreatedBy, CreatedAt)
                VALUES 
                    (@ServiceId, @EmployeeId, @CurrentDate, @StartTime, @EndTime, 
                     @Capacity, @Capacity, 1, @CreatedBy, GETDATE());
            END
        END
        
        SET @CurrentDate = DATEADD(DAY, 1, @CurrentDate);
    END
    
    SELECT @@ROWCOUNT AS SlotsCreated;
END
GO

-- SP: Book Physical Therapy Appointment
GO
CREATE PROCEDURE [dbo].[sp_PTBookAppointment]
    @SlotId BIGINT,
    @PatientId BIGINT,
    @IsFirstVisit BIT = 0,
    @ChiefComplaint NVARCHAR(500) = NULL,
    @PatientNotes NVARCHAR(500) = NULL,
    @CreatedBy BIGINT,
    @AppointmentId BIGINT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    
    BEGIN TRY
        -- Check if slot is available
        DECLARE @AvailableCapacity INT, @ServiceId BIGINT, @EmployeeId BIGINT,
                @SlotDate DATE, @StartTime TIME, @EndTime TIME;
        
        SELECT 
            @AvailableCapacity = AvailableCapacity,
            @ServiceId = ServiceId,
            @EmployeeId = ISNULL(EmployeeId, 0), -- Will be assigned later if NULL
            @SlotDate = SlotDate,
            @StartTime = SlotStartTime,
            @EndTime = SlotEndTime
        FROM [dbo].[PhysicalTherapyAvailabilitySlots]
        WHERE SlotId = @SlotId AND IsActive = 1;
        
        IF @AvailableCapacity <= 0
        BEGIN
            RAISERROR('No available capacity for this slot', 16, 1);
            RETURN;
        END
        
        -- If no specific employee assigned to slot, assign any available therapist
        IF @EmployeeId = 0
        BEGIN
            SELECT TOP 1 @EmployeeId = EmployeeId
            FROM [dbo].[Employees]
            WHERE IsActive = 1 AND IsDeleted = 0
            ORDER BY EmployeeId;
        END
        
        -- Create appointment
        INSERT INTO [dbo].[PhysicalTherapyAppointments]
            (SlotId, PatientId, ServiceId, EmployeeId, AppointmentDate, 
             AppointmentStartTime, AppointmentEndTime, Status, IsFirstVisit,
             ChiefComplaint, PatientNotes, CreatedBy, CreatedAt)
        VALUES
            (@SlotId, @PatientId, @ServiceId, @EmployeeId, @SlotDate,
             @StartTime, @EndTime, 'Scheduled', @IsFirstVisit,
             @ChiefComplaint, @PatientNotes, @CreatedBy, GETDATE());
        
        SET @AppointmentId = SCOPE_IDENTITY();
        
        -- Decrease available capacity
        UPDATE [dbo].[PhysicalTherapyAvailabilitySlots]
        SET AvailableCapacity = AvailableCapacity - 1,
            UpdatedBy = @CreatedBy,
            UpdatedAt = GETDATE()
        WHERE SlotId = @SlotId;
        
        -- Log history
        INSERT INTO [dbo].[PhysicalTherapyAppointmentHistory]
            (AppointmentId, Action, NewStatus, NewSlotId, NewDate, NewTime, ChangedBy, ChangedAt)
        VALUES
            (@AppointmentId, 'Created', 'Scheduled', @SlotId, @SlotDate, @StartTime, @CreatedBy, GETDATE());
        
        COMMIT TRANSACTION;
        
        SELECT @AppointmentId AS AppointmentId, 'Success' AS Result;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- SP: Cancel Physical Therapy Appointment
GO
CREATE PROCEDURE [dbo].[sp_PTCancelAppointment]
    @AppointmentId BIGINT,
    @CancellationReason NVARCHAR(500),
    @CancelledBy BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    
    BEGIN TRY
        DECLARE @SlotId BIGINT, @OldStatus NVARCHAR(20);
        
        SELECT @SlotId = SlotId, @OldStatus = Status
        FROM [dbo].[PhysicalTherapyAppointments]
        WHERE AppointmentId = @AppointmentId;
        
        -- Update appointment status
        UPDATE [dbo].[PhysicalTherapyAppointments]
        SET Status = 'Cancelled',
            CancellationReason = @CancellationReason,
            UpdatedBy = @CancelledBy,
            UpdatedAt = GETDATE()
        WHERE AppointmentId = @AppointmentId;
        
        -- Increase available capacity
        UPDATE [dbo].[PhysicalTherapyAvailabilitySlots]
        SET AvailableCapacity = AvailableCapacity + 1,
            UpdatedBy = @CancelledBy,
            UpdatedAt = GETDATE()
        WHERE SlotId = @SlotId;
        
        -- Log history
        INSERT INTO [dbo].[PhysicalTherapyAppointmentHistory]
            (AppointmentId, Action, OldStatus, NewStatus, ChangeReason, ChangedBy, ChangedAt)
        VALUES
            (@AppointmentId, 'Cancelled', @OldStatus, 'Cancelled', @CancellationReason, @CancelledBy, GETDATE());
        
        COMMIT TRANSACTION;
        
        SELECT 'Success' AS Result, @AppointmentId AS AppointmentId;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- =============================================
-- 7. SAMPLE DATA (Optional - for testing)
-- =============================================

-- You can uncomment this section to insert sample data for testing

/*
-- Sample: Create a recurring availability template for Monday mornings
INSERT INTO [dbo].[PhysicalTherapyRecurringAvailability]
    (ServiceId, EmployeeId, DayOfWeek, StartTime, EndTime, TotalCapacity, IsActive, 
     EffectiveFromDate, CreatedBy, CreatedAt)
VALUES
    (1, 1, 1, '09:00:00', '10:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    (1, 1, 1, '10:00:00', '11:00:00', 4, 1, '2025-10-27', 1, GETDATE()),
    (1, 1, 1, '11:00:00', '12:00:00', 4, 1, '2025-10-27', 1, GETDATE());

-- Generate slots for next 30 days
DECLARE @NewAppointmentId BIGINT;
EXEC [dbo].[sp_PTGenerateSlotsFromTemplate] 
    @TemplateId = 1, 
    @StartDate = '2025-10-27', 
    @EndDate = '2025-11-27', 
    @CreatedBy = 1;
*/

PRINT 'Physical Therapy Appointment System created successfully!';
PRINT '';
PRINT 'Tables Created:';
PRINT '  1. PhysicalTherapyAvailabilitySlots - Define hourly time slots with capacity';
PRINT '  2. PhysicalTherapyAppointments - Patient appointment bookings';
PRINT '  3. PhysicalTherapyAppointmentHistory - Audit trail for all changes';
PRINT '  4. PhysicalTherapyRecurringAvailability - Templates for recurring schedules';
PRINT '';
PRINT 'Views Created:';
PRINT '  1. vw_PTAvailableSlotsSummary - Available slots overview';
PRINT '  2. vw_PTPatientAppointmentsOverview - Patient appointment details';
PRINT '  3. vw_PTTherapistDailySchedule - Therapist daily schedule';
PRINT '';
PRINT 'Stored Procedures Created:';
PRINT '  1. sp_PTGenerateSlotsFromTemplate - Auto-generate slots from templates';
PRINT '  2. sp_PTBookAppointment - Book a new appointment';
PRINT '  3. sp_PTCancelAppointment - Cancel an existing appointment';
PRINT '';
PRINT 'Next Steps:';
PRINT '  1. Create recurring availability templates using PhysicalTherapyRecurringAvailability table';
PRINT '  2. Generate time slots using sp_PTGenerateSlotsFromTemplate';
PRINT '  3. Book patient appointments using sp_PTBookAppointment';
PRINT '  4. Monitor appointments using the provided views';
GO

