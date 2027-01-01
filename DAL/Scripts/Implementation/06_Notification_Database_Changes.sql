-- =========================================
-- Notification System Database Changes
-- =========================================
-- This script creates tables for the notification and reminder system
-- Tables: NotificationLogs, NotificationTemplates, PatientNotificationPreferences
-- =========================================
-- Drop existing tables if they exist (to ensure correct data types)
-- =========================================

IF EXISTS (SELECT * FROM sysobjects WHERE name='NotificationLogs' AND xtype='U')
BEGIN
    DROP TABLE [dbo].[NotificationLogs]
END
GO

IF EXISTS (SELECT * FROM sysobjects WHERE name='PatientNotificationPreferences' AND xtype='U')
BEGIN
    DROP TABLE [dbo].[PatientNotificationPreferences]
END
GO

-- =========================================
-- Create NotificationTemplates Table
-- =========================================

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='NotificationTemplates' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[NotificationTemplates] (
        [TemplateId] [int] IDENTITY(1,1) NOT NULL,
        [TemplateName] [nvarchar](100) NOT NULL,
        [Subject] [nvarchar](200) NOT NULL,
        [Body] [nvarchar](max) NOT NULL,
        [NotificationType] [nvarchar](50) NOT NULL, -- Email, SMS, Push
        [Language] [nvarchar](10) NOT NULL DEFAULT 'fa', -- fa, en
        [IsActive] [bit] NOT NULL DEFAULT 1,
        [CreatedAt] [datetime2] NOT NULL DEFAULT GETUTCDATE(),
        [UpdatedAt] [datetime2] NULL,
        [CreatedBy] [int] NULL,
        [UpdatedBy] [int] NULL,
        CONSTRAINT [PK_NotificationTemplates] PRIMARY KEY CLUSTERED ([TemplateId] ASC)
    )
END
GO

-- =========================================
-- Create NotificationLogs Table
-- =========================================
    CREATE TABLE [dbo].[NotificationLogs] (
        [LogId] [bigint] IDENTITY(1,1) NOT NULL,
        [PatientId] [bigint] NOT NULL,
        [AppointmentId] [bigint] NULL,
        [VisitId] [bigint] NULL,
        [TemplateId] [int] NULL,
        [NotificationType] [nvarchar](50) NOT NULL, -- Email, SMS, Push
        [Subject] [nvarchar](200) NULL,
        [Message] [nvarchar](max) NOT NULL,
        [Recipient] [nvarchar](255) NOT NULL, -- Email address or phone number
        [Status] [nvarchar](50) NOT NULL, -- Sent, Failed, Pending
        [ErrorMessage] [nvarchar](500) NULL,
        [SentAt] [datetime2] NULL,
        [ScheduledAt] [datetime2] NULL,
        [CreatedAt] [datetime2] NOT NULL DEFAULT GETUTCDATE(),
        [CreatedBy] [int] NULL,
        CONSTRAINT [PK_NotificationLogs] PRIMARY KEY CLUSTERED ([LogId] ASC)
    )
GO

-- =========================================
-- Create PatientNotificationPreferences Table
-- =========================================
    CREATE TABLE [dbo].[PatientNotificationPreferences] (
        [PreferenceId] [bigint] IDENTITY(1,1) NOT NULL,
        [PatientId] [bigint] NOT NULL,
        [EmailEnabled] [bit] NOT NULL DEFAULT 1,
        [SmsEnabled] [bit] NOT NULL DEFAULT 1,
        [PushEnabled] [bit] NOT NULL DEFAULT 0,
        [AppointmentReminders] [bit] NOT NULL DEFAULT 1,
        [VisitReminders] [bit] NOT NULL DEFAULT 1,
        [PaymentReminders] [bit] NOT NULL DEFAULT 1,
        [MarketingMessages] [bit] NOT NULL DEFAULT 0,
        [PreferredLanguage] [nvarchar](10) NOT NULL DEFAULT 'fa',
        [CreatedAt] [datetime2] NOT NULL DEFAULT GETUTCDATE(),
        [UpdatedAt] [datetime2] NULL,
        [CreatedBy] [int] NULL,
        [UpdatedBy] [int] NULL,
        CONSTRAINT [PK_PatientNotificationPreferences] PRIMARY KEY CLUSTERED ([PreferenceId] ASC)
    )
GO

-- =========================================
-- Add Foreign Key Constraints
-- =========================================

-- NotificationLogs foreign keys
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_NotificationLogs_Patients')
BEGIN
    ALTER TABLE [dbo].[NotificationLogs] WITH CHECK ADD CONSTRAINT [FK_NotificationLogs_Patients]
        FOREIGN KEY([PatientId]) REFERENCES [dbo].[Patients] ([PatientId])
        ON DELETE CASCADE
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_NotificationLogs_Appointments')
BEGIN
    ALTER TABLE [dbo].[NotificationLogs] WITH CHECK ADD CONSTRAINT [FK_NotificationLogs_Appointments]
        FOREIGN KEY([AppointmentId]) REFERENCES [dbo].[Appointments] ([AppointmentId])
        ON DELETE NO ACTION
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_NotificationLogs_Visits')
BEGIN
    ALTER TABLE [dbo].[NotificationLogs] WITH CHECK ADD CONSTRAINT [FK_NotificationLogs_Visits]
        FOREIGN KEY([VisitId]) REFERENCES [dbo].[Visits] ([VisitId])
        ON DELETE NO ACTION
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_NotificationLogs_NotificationTemplates')
BEGIN
    ALTER TABLE [dbo].[NotificationLogs] WITH CHECK ADD CONSTRAINT [FK_NotificationLogs_NotificationTemplates]
        FOREIGN KEY([TemplateId]) REFERENCES [dbo].[NotificationTemplates] ([TemplateId])
        ON DELETE SET NULL
END
GO

-- PatientNotificationPreferences foreign key
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_PatientNotificationPreferences_Patients')
BEGIN
    ALTER TABLE [dbo].[PatientNotificationPreferences] WITH CHECK ADD CONSTRAINT [FK_PatientNotificationPreferences_Patients]
        FOREIGN KEY([PatientId]) REFERENCES [dbo].[Patients] ([PatientId])
        ON DELETE CASCADE
END
GO

-- =========================================
-- Create Indexes for Performance
-- =========================================

-- NotificationLogs indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_NotificationLogs_PatientId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_NotificationLogs_PatientId] ON [dbo].[NotificationLogs]
        ([PatientId] ASC)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_NotificationLogs_AppointmentId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_NotificationLogs_AppointmentId] ON [dbo].[NotificationLogs]
        ([AppointmentId] ASC)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_NotificationLogs_VisitId')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_NotificationLogs_VisitId] ON [dbo].[NotificationLogs]
        ([VisitId] ASC)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_NotificationLogs_Status_SentAt')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_NotificationLogs_Status_SentAt] ON [dbo].[NotificationLogs]
        ([Status] ASC, [SentAt] DESC)
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_NotificationLogs_ScheduledAt')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_NotificationLogs_ScheduledAt] ON [dbo].[NotificationLogs]
        ([ScheduledAt] ASC)
END
GO

-- NotificationTemplates indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_NotificationTemplates_NotificationType_IsActive')
BEGIN
    CREATE NONCLUSTERED INDEX [IX_NotificationTemplates_NotificationType_IsActive] ON [dbo].[NotificationTemplates]
        ([NotificationType] ASC, [IsActive] ASC)
END
GO

-- PatientNotificationPreferences indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_PatientNotificationPreferences_PatientId')
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_PatientNotificationPreferences_PatientId] ON [dbo].[PatientNotificationPreferences]
        ([PatientId] ASC)
END
GO

-- =========================================
-- Insert Default Notification Templates
-- =========================================

-- Email templates for appointment reminders
IF NOT EXISTS (SELECT * FROM [dbo].[NotificationTemplates] WHERE [TemplateName] = 'AppointmentReminder24h')
BEGIN
    INSERT INTO [dbo].[NotificationTemplates] ([TemplateName], [Subject], [Body], [NotificationType], [Language], [IsActive])
    VALUES (
        'AppointmentReminder24h',
        'یادآوری نوبت کلینیک رویا - {{PatientName}}',
        '<div dir="rtl" style="font-family: Tahoma, Arial, sans-serif;">
            <h2>یادآوری نوبت کلینیک رویا</h2>
            <p>سلام {{PatientName}} عزیز،</p>
            <p>این پیام برای یادآوری نوبت شما ارسال شده است:</p>
            <div style="background-color: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0;">
                <p><strong>تاریخ نوبت:</strong> {{AppointmentDate}}</p>
                <p><strong>زمان نوبت:</strong> {{AppointmentTime}}</p>
                <p><strong>پزشک:</strong> {{DoctorName}}</p>
                <p><strong>خدمت:</strong> {{ServiceName}}</p>
                <p><strong>مکان:</strong> {{ClinicAddress}}</p>
            </div>
            <p>لطفاً در زمان تعیین شده در کلینیک حضور یابید.</p>
            <p>در صورت نیاز به تغییر نوبت، لطفاً با شماره {{ClinicPhone}} تماس بگیرید.</p>
            <br>
            <p>با تشکر<br>کلینیک رویا</p>
        </div>',
        'Email',
        'fa',
        1
    )
END
GO

-- SMS template for appointment reminders
IF NOT EXISTS (SELECT * FROM [dbo].[NotificationTemplates] WHERE [TemplateName] = 'AppointmentReminderSMS24h')
BEGIN
    INSERT INTO [dbo].[NotificationTemplates] ([TemplateName], [Subject], [Body], [NotificationType], [Language], [IsActive])
    VALUES (
        'AppointmentReminderSMS24h',
        'Appointment Reminder',
        'یادآوری نوبت کلینیک رویا
{{PatientName}} عزیز
نوبت شما: {{AppointmentDate}} ساعت {{AppointmentTime}}
پزشک: {{DoctorName}}
خدمت: {{ServiceName}}
آدرس: {{ClinicAddress}}
تلفن: {{ClinicPhone}}',
        'SMS',
        'fa',
        1
    )
END
GO

-- Email template for visit reminders
IF NOT EXISTS (SELECT * FROM [dbo].[NotificationTemplates] WHERE [TemplateName] = 'VisitReminder')
BEGIN
    INSERT INTO [dbo].[NotificationTemplates] ([TemplateName], [Subject], [Body], [NotificationType], [Language], [IsActive])
    VALUES (
        'VisitReminder',
        'یادآوری ویزیت - {{PatientName}}',
        '<div dir="rtl" style="font-family: Tahoma, Arial, sans-serif;">
            <h2>یادآوری ویزیت</h2>
            <p>سلام {{PatientName}} عزیز،</p>
            <p>زمان ویزیت بعدی شما نزدیک است.</p>
            <div style="background-color: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0;">
                <p><strong>تاریخ ویزیت:</strong> {{VisitDate}}</p>
                <p><strong>پزشک:</strong> {{DoctorName}}</p>
            </div>
            <p>برای برنامه‌ریزی بهتر، لطفاً با کلینیک تماس بگیرید.</p>
            <br>
            <p>با تشکر<br>کلینیک رویا</p>
        </div>',
        'Email',
        'fa',
        1
    )
END
GO

-- Email template for payment reminders
IF NOT EXISTS (SELECT * FROM [dbo].[NotificationTemplates] WHERE [TemplateName] = 'PaymentReminder')
BEGIN
    INSERT INTO [dbo].[NotificationTemplates] ([TemplateName], [Subject], [Body], [NotificationType], [Language], [IsActive])
    VALUES (
        'PaymentReminder',
        'یادآوری پرداخت صورتحساب - {{PatientName}}',
        '<div dir="rtl" style="font-family: Tahoma, Arial, sans-serif;">
            <h2>یادآوری پرداخت صورتحساب</h2>
            <p>سلام {{PatientName}} عزیز،</p>
            <p>شما یک صورتحساب پرداخت نشده دارید:</p>
            <div style="background-color: #f8f9fa; padding: 15px; border-radius: 5px; margin: 15px 0;">
                <p><strong>شماره صورتحساب:</strong> {{BillNumber}}</p>
                <p><strong>مبلغ:</strong> {{Amount}} ریال</p>
                <p><strong>سررسید:</strong> {{DueDate}}</p>
                <p><strong>خدمات:</strong> {{ServiceName}}</p>
            </div>
            <p>لطفاً نسبت به پرداخت صورتحساب در سررسید اقدام فرمایید.</p>
            <p>برای اطلاعات بیشتر با شماره {{ClinicPhone}} تماس بگیرید.</p>
            <br>
            <p>با تشکر<br>کلینیک رویا</p>
        </div>',
        'Email',
        'fa',
        1
    )
END
GO

PRINT 'Notification system database changes completed successfully!'
GO
