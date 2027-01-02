-- =============================================
-- Script: 27_Referrals_Database_Changes.sql
-- Adds the tables for sending a patient, with documents, from one clinic to another.
-- Make a backup first, and run this before deploying the version of the app that needs it. It runs once.
-- =============================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID('dbo.Referrals', 'U') IS NULL
BEGIN
BEGIN TRANSACTION;

ALTER TABLE dbo.Clinics ADD AcceptsReferrals bit NOT NULL CONSTRAINT DF_Clinics_AcceptsReferrals DEFAULT 1;

CREATE TABLE dbo.Referrals (
    ReferralId bigint NOT NULL IDENTITY,
    FromClinicId int NOT NULL,
    ToClinicId int NOT NULL,
    ForWhom nvarchar(110) NULL,
    PatientId bigint NOT NULL,
    ReceivedPatientId bigint NULL,
    Status int NOT NULL,
    PatientAgreed bit NOT NULL,
    SentAt datetime2 NOT NULL,
    ChangedAt datetime2 NOT NULL,
    FromSeenAt datetime2 NULL,
    ToSeenAt datetime2 NULL,
    CONSTRAINT PK_Referrals PRIMARY KEY (ReferralId),
    CONSTRAINT FK_Referrals_Clinics_FromClinicId FOREIGN KEY (FromClinicId) REFERENCES dbo.Clinics (ClinicId),
    CONSTRAINT FK_Referrals_Clinics_ToClinicId FOREIGN KEY (ToClinicId) REFERENCES dbo.Clinics (ClinicId),
    CONSTRAINT FK_Referrals_Patients_PatientId FOREIGN KEY (PatientId) REFERENCES dbo.Patients (PatientId),
    CONSTRAINT FK_Referrals_Patients_ReceivedPatientId FOREIGN KEY (ReceivedPatientId) REFERENCES dbo.Patients (PatientId)
);

CREATE TABLE dbo.ReferralEntries (
    ReferralEntryId bigint NOT NULL IDENTITY,
    ReferralId bigint NOT NULL,
    Kind int NOT NULL,
    ClinicId int NOT NULL,
    UserId int NOT NULL,
    UserName nvarchar(110) NOT NULL,
    Text nvarchar(4000) NULL,
    CreatedAt datetime2 NOT NULL,
    CONSTRAINT PK_ReferralEntries PRIMARY KEY (ReferralEntryId),
    CONSTRAINT FK_ReferralEntries_Clinics_ClinicId FOREIGN KEY (ClinicId) REFERENCES dbo.Clinics (ClinicId),
    CONSTRAINT FK_ReferralEntries_Referrals_ReferralId FOREIGN KEY (ReferralId) REFERENCES dbo.Referrals (ReferralId) ON DELETE CASCADE
);

CREATE TABLE dbo.ReferralFiles (
    ReferralFileId bigint NOT NULL IDENTITY,
    ReferralEntryId bigint NOT NULL,
    PatientDocumentId bigint NOT NULL,
    ReceivedDocumentId bigint NULL,
    CONSTRAINT PK_ReferralFiles PRIMARY KEY (ReferralFileId),
    CONSTRAINT FK_ReferralFiles_PatientDocuments_PatientDocumentId FOREIGN KEY (PatientDocumentId) REFERENCES dbo.PatientDocuments (PatientDocumentId),
    CONSTRAINT FK_ReferralFiles_PatientDocuments_ReceivedDocumentId FOREIGN KEY (ReceivedDocumentId) REFERENCES dbo.PatientDocuments (PatientDocumentId),
    CONSTRAINT FK_ReferralFiles_ReferralEntries_ReferralEntryId FOREIGN KEY (ReferralEntryId) REFERENCES dbo.ReferralEntries (ReferralEntryId) ON DELETE CASCADE
);

CREATE INDEX IX_Referrals_From ON dbo.Referrals (FromClinicId, ChangedAt);
CREATE INDEX IX_Referrals_To ON dbo.Referrals (ToClinicId, ChangedAt);
CREATE INDEX IX_Referrals_Patient ON dbo.Referrals (PatientId);
CREATE INDEX IX_Referrals_ReceivedPatient ON dbo.Referrals (ReceivedPatientId);
CREATE INDEX IX_ReferralEntries_ClinicId ON dbo.ReferralEntries (ClinicId);
CREATE INDEX IX_ReferralEntries_Referral ON dbo.ReferralEntries (ReferralId);
CREATE INDEX IX_ReferralFiles_Entry ON dbo.ReferralFiles (ReferralEntryId);
CREATE INDEX IX_ReferralFiles_Document ON dbo.ReferralFiles (PatientDocumentId);
CREATE INDEX IX_ReferralFiles_ReceivedDocument ON dbo.ReferralFiles (ReceivedDocumentId);

COMMIT TRANSACTION;
END;
GO
