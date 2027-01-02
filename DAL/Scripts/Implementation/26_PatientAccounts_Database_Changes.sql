-- =============================================
-- Script: 26_PatientAccounts_Database_Changes.sql
-- Adds accounts for patients, and the phone number that each clinic has confirmed to be the patient's own.
-- That one stays empty for the patients that exist now: nobody has been asked yet.
-- It also gives Persian names to the visit and file types.
-- Make a backup first, and run this before deploying the version of the app that needs it. It runs once.
-- =============================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID('dbo.PatientAccounts', 'U') IS NULL
BEGIN
BEGIN TRANSACTION;

ALTER TABLE dbo.Patients ADD CheckedPhone nvarchar(20) NULL;

CREATE TABLE dbo.PatientAccounts (
    UserId int NOT NULL,
    IdentityType int NOT NULL,
    IdentityNumber nvarchar(20) NOT NULL,
    FirstName nvarchar(50) NOT NULL,
    LastName nvarchar(50) NOT NULL,
    Address nvarchar(250) NOT NULL,
    CreatedAt datetime2 NOT NULL,
    CONSTRAINT PK_PatientAccounts PRIMARY KEY (UserId),
    CONSTRAINT FK_PatientAccounts_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE
);

CREATE TABLE dbo.PhoneCodes (
    PhoneCodeId bigint NOT NULL IDENTITY,
    UserId int NOT NULL,
    Phone nvarchar(20) NOT NULL,
    SentAt datetime2 NOT NULL,
    Attempts int NOT NULL,
    CONSTRAINT PK_PhoneCodes PRIMARY KEY (PhoneCodeId),
    CONSTRAINT FK_PhoneCodes_AspNetUsers_UserId FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers (Id) ON DELETE CASCADE
);

CREATE INDEX IX_PhoneCodes_Phone_Time ON dbo.PhoneCodes (Phone, SentAt);
CREATE INDEX IX_PhoneCodes_User ON dbo.PhoneCodes (UserId);

-- Patients see these names now, so the ones that are still in English become Persian.
UPDATE t SET TypeName = n.fa FROM dbo.VisitTypes t JOIN (VALUES
    (N'Initial', N'ویزیت اول'),
    (N'Follow-up', N'ویزیت پیگیری'),
    (N'Emergency', N'ویزیت اورژانسی'),
    (N'Consultation', N'مشاوره'),
    (N'Check-up', N'معاینه دوره‌ای'),
    (N'Treatment', N'جلسه درمان'),
    (N'Assessment', N'ارزیابی'),
    (N'Re-evaluation', N'ارزیابی دوباره')
) AS n(en, fa) ON t.TypeName = n.en WHERE NOT EXISTS (SELECT 1 FROM dbo.VisitTypes o WHERE o.TypeName = n.fa);
UPDATE t SET TypeName = n.fa FROM dbo.DocumentTypes t JOIN (VALUES
    (N'Prescription', N'نسخه'),
    (N'Lab Results', N'نتیجه آزمایش'),
    (N'Imaging', N'تصویربرداری'),
    (N'Medical Report', N'گزارش پزشکی'),
    (N'Other', N'سایر')
) AS n(en, fa) ON t.TypeName = n.en WHERE NOT EXISTS (SELECT 1 FROM dbo.DocumentTypes o WHERE o.TypeName = n.fa);

COMMIT TRANSACTION;
END;
GO
