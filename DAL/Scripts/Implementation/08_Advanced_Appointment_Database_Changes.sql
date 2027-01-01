-- =============================================
-- 08_Advanced_Appointment_Database_Changes.sql
-- =============================================
-- Purpose: Add advanced appointment features including waitlist, recurring appointments, and no-show tracking
-- Changes: Create Waitlist, AppointmentRecurrences, NoShowReasons tables, add NoShowReasonId to Appointments
-- Note: All auditing will be done via C# code, no SQL triggers

-- =============================================
-- 1. CREATE NOSHOWREASONS TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='NoShowReasons' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[NoShowReasons](
        [NoShowReasonId] [int] IDENTITY(1,1) NOT NULL,
        [ReasonName] [nvarchar](100) NOT NULL,
        [Description] [nvarchar](500) NULL,
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [UpdatedAt] [datetime] NULL,
        CONSTRAINT [PK_NoShowReasons] PRIMARY KEY CLUSTERED ([NoShowReasonId] ASC),
        CONSTRAINT [UQ_NoShowReasons_ReasonName] UNIQUE NONCLUSTERED ([ReasonName] ASC)
    );

    -- Insert default no-show reasons
    INSERT INTO [dbo].[NoShowReasons] ([ReasonName], [Description], [IsActive]) VALUES
    ('Forgot Appointment', 'Patient forgot about the appointment', 1),
    ('Transportation Issues', 'Problems with transportation to clinic', 1),
    ('Family Emergency', 'Family emergency prevented attendance', 1),
    ('Work Conflict', 'Work-related scheduling conflict', 1),
    ('Weather Conditions', 'Bad weather prevented attendance', 1),
    ('Illness', 'Patient was ill and could not attend', 1),
    ('Double Booking', 'Patient had another appointment scheduled', 1),
    ('Other', 'Other unspecified reason', 1);
END
GO

-- =============================================
-- 2. CREATE WAITLIST TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Waitlist' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[Waitlist](
        [WaitlistId] [int] IDENTITY(1,1) NOT NULL,
        [PatientId] [int] NOT NULL,
        [ServiceId] [int] NOT NULL,
        [EmployeeId] [bigint] NULL,
        [PreferredDateFrom] [date] NULL,
        [PreferredDateTo] [date] NULL,
        [PreferredTimeFrom] [time] NULL,
        [PreferredTimeTo] [time] NULL,
        [Priority] [int] NOT NULL DEFAULT (1), -- 1=Low, 2=Medium, 3=High
        [Notes] [nvarchar](500) NULL,
        [Status] [nvarchar](20) NOT NULL DEFAULT ('Active'), -- Active, Booked, Cancelled, Expired
        [AddedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [BookedAt] [datetime] NULL,
        [ExpiresAt] [datetime] NULL,
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_Waitlist] PRIMARY KEY CLUSTERED ([WaitlistId] ASC),
        CONSTRAINT [CHK_Waitlist_DateRange] CHECK ([PreferredDateFrom] IS NULL OR [PreferredDateTo] IS NULL OR [PreferredDateFrom] <= [PreferredDateTo])
    );
END
GO

-- =============================================
-- 3. CREATE APPOINTMENTRECURRENCES TABLE
-- =============================================
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='AppointmentRecurrences' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[AppointmentRecurrences](
        [AppointmentRecurrenceId] [int] IDENTITY(1,1) NOT NULL,
        [BaseAppointmentId] [int] NOT NULL, -- Links to the original appointment
        [RecurrencePattern] [nvarchar](50) NOT NULL, -- Daily, Weekly, Monthly
        [Interval] [int] NOT NULL DEFAULT (1), -- Every X days/weeks/months
        [DaysOfWeek] [nvarchar](50) NULL, -- For weekly: '1,3,5' (Monday, Wednesday, Friday)
        [EndDate] [date] NULL, -- When the recurrence ends
        [Occurrences] [int] NULL, -- Alternative to EndDate: number of occurrences
        [IsActive] [bit] NOT NULL DEFAULT (1),
        [CreatedAt] [datetime] NOT NULL DEFAULT (GETUTCDATE()),
        [CreatedBy] [bigint] NOT NULL,
        [UpdatedAt] [datetime] NULL,
        [UpdatedBy] [bigint] NULL,
        CONSTRAINT [PK_AppointmentRecurrences] PRIMARY KEY CLUSTERED ([AppointmentRecurrenceId] ASC),
        CONSTRAINT [CHK_AppointmentRecurrences_EndCondition] CHECK (
            ([EndDate] IS NOT NULL AND [Occurrences] IS NULL) OR
            ([EndDate] IS NULL AND [Occurrences] IS NOT NULL) OR
            ([EndDate] IS NULL AND [Occurrences] IS NULL)
        )
    );
END
GO

-- =============================================
-- 4. ALTER APPOINTMENTS TABLE
-- =============================================
-- Add NoShowReasonId column to Appointments table
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'NoShowReasonId')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [NoShowReasonId] [int] NULL;
END

-- Add RoomId column if not exists (for room availability checking)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'RoomId')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [RoomId] [int] NULL;
END

-- Add RecurrenceParentId column (for linking recurring appointments)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'RecurrenceParentId')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [RecurrenceParentId] [int] NULL;
END

-- Add WaitlistId column (for tracking appointments created from waitlist)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'WaitlistId')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [WaitlistId] [int] NULL;
END

-- Add ReminderSent column (for tracking reminder notifications)
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'ReminderSent')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [ReminderSent] [bit] NOT NULL DEFAULT (0);
END

-- Add ReminderSentAt column
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Appointments') AND name = 'ReminderSentAt')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD [ReminderSentAt] [datetime] NULL;
END

GO

-- =============================================
-- 5. CREATE FOREIGN KEY CONSTRAINTS
-- =============================================
-- Appointments.NoShowReasonId -> NoShowReasons.NoShowReasonId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_NoShowReasons')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [FK_Appointments_NoShowReasons] FOREIGN KEY([NoShowReasonId])
    REFERENCES [dbo].[NoShowReasons] ([NoShowReasonId]);
END

-- Appointments.RoomId -> Rooms.RoomId (assuming Rooms table exists)
IF EXISTS (SELECT * FROM sysobjects WHERE name='Rooms' AND xtype='U')
BEGIN
    IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_Rooms')
    BEGIN
        ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [FK_Appointments_Rooms] FOREIGN KEY([RoomId])
        REFERENCES [dbo].[Rooms] ([RoomId]);
    END
END

-- Appointments.RecurrenceParentId -> Appointments.Id (self-reference)
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_RecurrenceParent')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [FK_Appointments_RecurrenceParent] FOREIGN KEY([RecurrenceParentId])
    REFERENCES [dbo].[Appointments] ([AppointmentId]);
END

-- Appointments.WaitlistId -> Waitlist.WaitlistId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Appointments_Waitlist')
BEGIN
    ALTER TABLE [dbo].[Appointments] ADD CONSTRAINT [FK_Appointments_Waitlist] FOREIGN KEY([WaitlistId])
    REFERENCES [dbo].[Waitlist] ([WaitlistId]);
END

-- Waitlist.PatientId -> Patients.Id
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Waitlist_Patients')
BEGIN
    ALTER TABLE [dbo].[Waitlist] ADD CONSTRAINT [FK_Waitlist_Patients] FOREIGN KEY([PatientId])
    REFERENCES [dbo].[Patients] ([PatientId]);
END

-- Waitlist.ServiceId -> Services.Id
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Waitlist_Services')
BEGIN
    ALTER TABLE [dbo].[Waitlist] ADD CONSTRAINT [FK_Waitlist_Services] FOREIGN KEY([ServiceId])
    REFERENCES [dbo].[Services] ([ServiceId]);
END

-- Waitlist.EmployeeId -> Employees.EmployeeId
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Waitlist_Employees')
BEGIN
    ALTER TABLE [dbo].[Waitlist] ADD CONSTRAINT [FK_Waitlist_Employees] FOREIGN KEY([EmployeeId])
    REFERENCES [dbo].[Employees] ([EmployeeId]);
END

-- AppointmentRecurrences.BaseAppointmentId -> Appointments.Id
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_AppointmentRecurrences_Appointments')
BEGIN
    ALTER TABLE [dbo].[AppointmentRecurrences] ADD CONSTRAINT [FK_AppointmentRecurrences_Appointments] FOREIGN KEY([BaseAppointmentId])
    REFERENCES [dbo].[Appointments] ([AppointmentId]);
END

GO

-- =============================================
-- 6. CREATE INDEXES FOR PERFORMANCE
-- =============================================
-- Waitlist indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Waitlist_PatientId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Waitlist_PatientId] ON [dbo].[Waitlist]
    ([PatientId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Waitlist_ServiceId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Waitlist_ServiceId] ON [dbo].[Waitlist]
    ([ServiceId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Waitlist_EmployeeId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Waitlist_EmployeeId] ON [dbo].[Waitlist]
    ([EmployeeId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Waitlist_Status_Priority')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Waitlist_Status_Priority] ON [dbo].[Waitlist]
    ([Status] ASC, [Priority] DESC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Waitlist_PreferredDateFrom')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Waitlist_PreferredDateFrom] ON [dbo].[Waitlist]
    ([PreferredDateFrom] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Waitlist_ExpiresAt')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Waitlist_ExpiresAt] ON [dbo].[Waitlist]
    ([ExpiresAt] ASC);
END

-- AppointmentRecurrences indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AppointmentRecurrences_BaseAppointmentId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AppointmentRecurrences_BaseAppointmentId] ON [dbo].[AppointmentRecurrences]
    ([BaseAppointmentId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_AppointmentRecurrences_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_AppointmentRecurrences_IsActive] ON [dbo].[AppointmentRecurrences]
    ([IsActive] ASC);
END

-- Appointments additional indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_NoShowReasonId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_NoShowReasonId] ON [dbo].[Appointments]
    ([NoShowReasonId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_RoomId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_RoomId] ON [dbo].[Appointments]
    ([RoomId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_RecurrenceParentId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_RecurrenceParentId] ON [dbo].[Appointments]
    ([RecurrenceParentId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_WaitlistId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_WaitlistId] ON [dbo].[Appointments]
    ([WaitlistId] ASC);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_ReminderSent')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_ReminderSent] ON [dbo].[Appointments]
    ([ReminderSent] ASC);
END

-- Composite indexes for common queries
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_Status_Date_Room')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_Status_Date_Room] ON [dbo].[Appointments]
    ([AppointmentStatusId] ASC, [StartTime] ASC, [RoomId] ASC);
    
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Appointments_Employee_Date_Time')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_Appointments_Employee_StartTime] ON [dbo].[Appointments]
    ([EmployeeId] ASC, [StartTime] ASC);
END

GO

-- =============================================
-- 7. SET DEFAULT VALUES FOR EXISTING RECORDS
-- =============================================
-- Set default expiration date for active waitlist entries (30 days from now)
UPDATE [dbo].[Waitlist]
SET [ExpiresAt] = DATEADD(DAY, 30, [AddedAt])
WHERE [ExpiresAt] IS NULL AND [Status] = 'Active';

-- Set default ReminderSent to 0 for existing appointments
UPDATE [dbo].[Appointments]
SET [ReminderSent] = 0
WHERE [ReminderSent] IS NULL;

GO

PRINT 'Advanced appointment database changes completed successfully.'
GO
