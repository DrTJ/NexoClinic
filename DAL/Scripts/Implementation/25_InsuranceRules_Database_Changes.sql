-- =============================================
-- Script: 25_InsuranceRules_Database_Changes.sql
-- Adds what each insurance pays at each clinic. Until a clinic fills in its percentages, new bills have no insurance share,
-- because the 50, 70 and 90 percent of before were only examples. Existing bills do not change.
-- Make a backup first, and run this before deploying the version of the app that needs it. It runs once.
-- =============================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID('dbo.InsuranceRules', 'U') IS NULL
BEGIN
BEGIN TRANSACTION;

CREATE TABLE dbo.InsuranceRules (
    InsuranceRuleId int NOT NULL IDENTITY,
    ClinicId int NOT NULL,
    InsuranceId bigint NULL,
    ComplementaryInsuranceId int NULL,
    ServiceId bigint NULL,
    [Percent] decimal(5,2) NOT NULL,
    UpdatedAt datetime2 NOT NULL,
    UpdatedBy bigint NOT NULL,
    CONSTRAINT PK_InsuranceRules PRIMARY KEY (InsuranceRuleId),
    CONSTRAINT FK_InsuranceRules_Clinics_ClinicId FOREIGN KEY (ClinicId) REFERENCES dbo.Clinics (ClinicId),
    CONSTRAINT FK_InsuranceRules_Insurances_InsuranceId FOREIGN KEY (InsuranceId) REFERENCES dbo.Insurances (InsuranceId),
    CONSTRAINT FK_InsuranceRules_ComplementaryInsurances FOREIGN KEY (ComplementaryInsuranceId) REFERENCES dbo.ComplementaryInsurances (ComplementaryInsuranceId),
    CONSTRAINT FK_InsuranceRules_Services_ServiceId FOREIGN KEY (ServiceId) REFERENCES dbo.Services (ServiceId) ON DELETE CASCADE
);

CREATE INDEX IX_InsuranceRules_Clinic ON dbo.InsuranceRules (ClinicId);
CREATE INDEX IX_InsuranceRules_ComplementaryInsuranceId ON dbo.InsuranceRules (ComplementaryInsuranceId);
CREATE INDEX IX_InsuranceRules_InsuranceId ON dbo.InsuranceRules (InsuranceId);
CREATE INDEX IX_InsuranceRules_ServiceId ON dbo.InsuranceRules (ServiceId);

-- Patients can only have a supplementary insurance from its own list. Until now the patient form offered the ones that were
-- entered as an ordinary insurance of type 2, so those are added to that list.
INSERT INTO dbo.ComplementaryInsurances (InsuranceName, InsuranceCode, ContactPhone, IsActive, CreatedAt, CreatedBy, IsDeleted)
SELECT i.InsuranceName, i.InsuranceCode, i.ContactPhone, 1, SYSUTCDATETIME(), 0, 0
FROM dbo.Insurances i
WHERE i.InsuranceTypeId = 2 AND i.IsActive = 1 AND i.IsDeleted = 0
    AND NOT EXISTS (SELECT 1 FROM dbo.ComplementaryInsurances c WHERE c.InsuranceName = i.InsuranceName);

COMMIT TRANSACTION;
END;
GO
