-- Reminders for each clinic, and the messages to patients. See DAL/Scripts/Implementation/24_Reminders_Database_Changes.sql.
ALTER TABLE dbo."Clinics" ADD COLUMN "ReminderHours" integer DEFAULT 24;
ALTER TABLE dbo."Clinics" ALTER COLUMN "ReminderHours" DROP DEFAULT;
ALTER TABLE dbo."Clinics" ADD COLUMN "RemindPayments" boolean NOT NULL DEFAULT FALSE;
ALTER TABLE dbo."Clinics" ALTER COLUMN "RemindPayments" DROP DEFAULT;

-- Messages are sent in the name of each clinic, and the amount already names its currency.
UPDATE dbo."NotificationTemplates" SET
    "Subject" = REPLACE("Subject"::text, 'کلینیک رویا', '{{ClinicName}}'),
    "Body" = REPLACE(REPLACE("Body"::text, 'کلینیک رویا', '{{ClinicName}}'), '{{Amount}} ریال', '{{Amount}}');

INSERT INTO dbo."NotificationTemplates" ("TemplateName", "NotificationType", "Subject", "Body", "Language", "IsActive", "CreatedAt")
SELECT v.name, v.type, v.subject, v.body, 'fa', TRUE, NOW() AT TIME ZONE 'UTC' FROM (VALUES
    ('AppointmentReminder24h', 'Email', 'یادآوری نوبت {{AppointmentDate}}، {{ClinicName}}', E'سلام {{PatientName}}\nنوبت شما در {{ClinicName}}: {{AppointmentDate}} ساعت {{AppointmentTime}}\nپزشک: {{DoctorName}}\nنشانی: {{ClinicAddress}}\nاگر نمی‌توانید بیایید، لطفاً خبر دهید: {{ClinicPhone}}'),
    ('AppointmentReminderSMS24h', 'SMS', 'یادآوری نوبت', E'{{PatientName}}، نوبت شما در {{ClinicName}}: {{AppointmentDate}} ساعت {{AppointmentTime}}\nنشانی: {{ClinicAddress}}\nتلفن: {{ClinicPhone}}'),
    ('VisitReminder', 'Email', 'یادآوری ویزیت {{VisitDate}}، {{ClinicName}}', E'سلام {{PatientName}}\nویزیت بعدی شما در {{ClinicName}}: {{VisitDate}} ساعت {{VisitTime}}\nپزشک: {{DoctorName}}\nنشانی: {{ClinicAddress}}\nاگر نمی‌توانید بیایید، لطفاً خبر دهید: {{ClinicPhone}}'),
    ('VisitReminderSMS', 'SMS', 'یادآوری ویزیت', E'{{PatientName}}، ویزیت بعدی شما در {{ClinicName}}: {{VisitDate}} ساعت {{VisitTime}}\nتلفن: {{ClinicPhone}}'),
    ('PaymentReminder', 'Email', 'یادآوری پرداخت، {{ClinicName}}', E'سلام {{PatientName}}\nمانده صورتحساب {{BillNumber}} شما در {{ClinicName}}: {{Amount}}\nسررسید: {{DueDate}}\nاگر پرداخت کرده‌اید، این پیام را نادیده بگیرید. تلفن: {{ClinicPhone}}'),
    ('PaymentReminderSMS', 'SMS', 'یادآوری پرداخت', E'{{PatientName}}، مانده صورتحساب {{BillNumber}} شما در {{ClinicName}}: {{Amount}}\nتلفن: {{ClinicPhone}}')
) AS v(name, type, subject, body)
WHERE NOT EXISTS (SELECT 1 FROM dbo."NotificationTemplates" t WHERE t."TemplateName" = v.name);

-- The first lists on PostgreSQL gave "Scheduled" number 1 and "Confirmed" number 3, but the app knows them as 3 and 6.
-- Every appointment keeps the status that people see.
DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM dbo."AppointmentStatus" WHERE "AppointmentStatusId" = 1 AND "AppointmentStatusTitle_En" = 'Scheduled')
        AND EXISTS (SELECT 1 FROM dbo."AppointmentStatus" WHERE "AppointmentStatusId" = 3 AND "AppointmentStatusTitle_En" = 'Confirmed')
        AND NOT EXISTS (SELECT 1 FROM dbo."AppointmentStatus" WHERE "AppointmentStatusId" = 6)
    THEN
        INSERT INTO dbo."AppointmentStatus" ("AppointmentStatusId", "AppointmentStatusTitle", "AppointmentStatusTitle_En") VALUES (6, 'تأیید شده', 'Confirmed');
        UPDATE dbo."Appointments" SET "AppointmentStatusId" = 6 WHERE "AppointmentStatusId" = 3;
        UPDATE dbo."Appointments" SET "AppointmentStatusId" = 3 WHERE "AppointmentStatusId" = 1;
        UPDATE dbo."AppointmentStatus" SET "AppointmentStatusTitle" = 'زمان‌بندی شده', "AppointmentStatusTitle_En" = 'Scheduled' WHERE "AppointmentStatusId" = 3;
        UPDATE dbo."AppointmentStatus" SET "AppointmentStatusTitle" = 'در حال انجام', "AppointmentStatusTitle_En" = 'InProgress' WHERE "AppointmentStatusId" = 1;
    END IF;
END $$;
