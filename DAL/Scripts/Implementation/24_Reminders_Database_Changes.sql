-- =============================================
-- Script: 24_Reminders_Database_Changes.sql
-- Adds the reminder settings of each clinic, and the messages to patients that are missing. Appointment reminders start
-- 24 hours before, if the super admin has set up email or SMS. Payment reminders stay off until a clinic chooses them.
-- Make a backup first, and run this before deploying the version of the app that needs it. It runs once.
-- =============================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF COL_LENGTH('dbo.Clinics', 'ReminderHours') IS NULL
BEGIN
BEGIN TRANSACTION;

ALTER TABLE dbo.Clinics ADD ReminderHours int NULL CONSTRAINT DF_Clinics_ReminderHours DEFAULT 24 WITH VALUES,
    RemindPayments bit NOT NULL CONSTRAINT DF_Clinics_RemindPayments DEFAULT 0;

-- Messages are sent in the name of each clinic, and the amount already names its currency.
UPDATE dbo.NotificationTemplates SET
    Subject = REPLACE(Subject, N'کلینیک رویا', N'{{ClinicName}}'),
    Body = REPLACE(REPLACE(Body, N'کلینیک رویا', N'{{ClinicName}}'), N'{{Amount}} ریال', N'{{Amount}}');

INSERT INTO dbo.NotificationTemplates (TemplateName, NotificationType, Subject, Body, Language, IsActive, CreatedAt)
SELECT v.Name, v.Type, v.Subject, v.Body, N'fa', 1, SYSUTCDATETIME() FROM (VALUES
    (N'AppointmentReminder24h', N'Email', N'یادآوری نوبت {{AppointmentDate}}، {{ClinicName}}', N'سلام {{PatientName}}' + NCHAR(10) + N'نوبت شما در {{ClinicName}}: {{AppointmentDate}} ساعت {{AppointmentTime}}' + NCHAR(10) + N'پزشک: {{DoctorName}}' + NCHAR(10) + N'نشانی: {{ClinicAddress}}' + NCHAR(10) + N'اگر نمی‌توانید بیایید، لطفاً خبر دهید: {{ClinicPhone}}'),
    (N'AppointmentReminderSMS24h', N'SMS', N'یادآوری نوبت', N'{{PatientName}}، نوبت شما در {{ClinicName}}: {{AppointmentDate}} ساعت {{AppointmentTime}}' + NCHAR(10) + N'نشانی: {{ClinicAddress}}' + NCHAR(10) + N'تلفن: {{ClinicPhone}}'),
    (N'VisitReminder', N'Email', N'یادآوری ویزیت {{VisitDate}}، {{ClinicName}}', N'سلام {{PatientName}}' + NCHAR(10) + N'ویزیت بعدی شما در {{ClinicName}}: {{VisitDate}} ساعت {{VisitTime}}' + NCHAR(10) + N'پزشک: {{DoctorName}}' + NCHAR(10) + N'نشانی: {{ClinicAddress}}' + NCHAR(10) + N'اگر نمی‌توانید بیایید، لطفاً خبر دهید: {{ClinicPhone}}'),
    (N'VisitReminderSMS', N'SMS', N'یادآوری ویزیت', N'{{PatientName}}، ویزیت بعدی شما در {{ClinicName}}: {{VisitDate}} ساعت {{VisitTime}}' + NCHAR(10) + N'تلفن: {{ClinicPhone}}'),
    (N'PaymentReminder', N'Email', N'یادآوری پرداخت، {{ClinicName}}', N'سلام {{PatientName}}' + NCHAR(10) + N'مانده صورتحساب {{BillNumber}} شما در {{ClinicName}}: {{Amount}}' + NCHAR(10) + N'سررسید: {{DueDate}}' + NCHAR(10) + N'اگر پرداخت کرده‌اید، این پیام را نادیده بگیرید. تلفن: {{ClinicPhone}}'),
    (N'PaymentReminderSMS', N'SMS', N'یادآوری پرداخت', N'{{PatientName}}، مانده صورتحساب {{BillNumber}} شما در {{ClinicName}}: {{Amount}}' + NCHAR(10) + N'تلفن: {{ClinicPhone}}')
) AS v(Name, Type, Subject, Body)
WHERE NOT EXISTS (SELECT 1 FROM dbo.NotificationTemplates t WHERE t.TemplateName = v.Name);

COMMIT TRANSACTION;
END;
GO

-- The app knows the statuses by number. If this prints a warning, tell the developer before using the new version.
IF EXISTS (SELECT 1 FROM (VALUES (2, 'Completed'), (3, 'Scheduled'), (4, 'Cancelled'), (5, 'NoShow'), (6, 'Confirmed')) AS expected(Id, Title)
    LEFT JOIN dbo.AppointmentStatus s ON s.AppointmentStatusId = expected.Id
    WHERE s.AppointmentStatusId IS NULL OR REPLACE(REPLACE(s.AppointmentStatusTitle_En, '-', ''), ' ', '') <> expected.Title)
    PRINT 'WARNING: the numbers in dbo.AppointmentStatus are not the ones that the app expects.';
GO
